"""Strict serialized MonoBehaviour decoding using the shipped managed assemblies."""

from pathlib import Path
import sys

PROJECT = Path(__file__).resolve().parent.parent
sys.path[:0] = [str(PROJECT / "Temp/PythonDeps"), str(PROJECT / "Temp/TypeTreeDeps")]

from UnityPy.enums import ClassIDType
from UnityPy.helpers.Tpk import get_typetree_node
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator
from UnityPy.helpers import TypeTreeHelper


def create_generator(data: Path, version: str):
    generator = TypeTreeGenerator(version)
    generator.load_local_dll_folder(str(data / "Managed"))
    return generator


def behaviour_node(reader, generator):
    """Get a generated tree with the version-matched native header."""
    head = reader.parse_monobehaviour_head()
    script = head.m_Script.read()
    full_name = ".".join(part for part in (script.m_Namespace, script.m_ClassName) if part)
    node = generator.get_nodes_up(script.m_AssemblyName, full_name)
    # The generator's abbreviated native header omits the Enabled alignment.
    # UnityPy's versioned native header preserves the actual player layout.
    header = get_typetree_node(ClassIDType.MonoBehaviour, reader.version)
    node.m_Children = list(header.m_Children) + list(node.m_Children[4:])
    # Generator 0.0.10 labels string[] as string with a string element array.
    # Distinguish it from UTF-8 strings (char array) for UnityPy's parser.
    for child in node.traverse():
        if (child.m_Type == "string" and child.m_Children
                and child.m_Children[0].m_Type == "Array"
                and len(child.m_Children[0].m_Children) == 2
                and child.m_Children[0].m_Children[1].m_Type == "string"):
            child.m_Type = "vector"
    return full_name, node


def read_behaviour_prefix(reader, generator, last_field):
    """Decode an explicit prefix, recording byte bounds; do not claim full decoding.

    Used for NetworkProjectConfig.Config: the following prefab registry uses
    managed references, which this decoder deliberately leaves untouched.
    """
    full_name, node = behaviour_node(reader, generator)
    reader.reset()
    start = reader.Position
    config = TypeTreeHelper.TypeTreeConfig(True, reader.assets_file, False)
    result = {}
    for child in node.m_Children:
        result[child.m_Name] = TypeTreeHelper.read_value(child, reader.reader, config)
        if child.m_Name == last_field:
            return full_name, result, reader.Position - start
    raise ValueError(f"{full_name}: prefix field {last_field!r} was not found")


def read_behaviour(reader, generator):
    """Decode complete data; never suppress an unread-byte or range error."""
    full_name, node = behaviour_node(reader, generator)
    # The accelerated decoder caches the unadjusted tree layout; use the
    # Python decoder for these explicitly normalized generated trees.
    reader.reset()
    start = reader.Position
    config = TypeTreeHelper.TypeTreeConfig(True, reader.assets_file, False)
    result = TypeTreeHelper.read_value(node, reader.reader, config)
    consumed = reader.Position - start
    if consumed != reader.byte_size:
        raise ValueError(f"{full_name}: read {consumed} of {reader.byte_size} bytes")
    return full_name, result
