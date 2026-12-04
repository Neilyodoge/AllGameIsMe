using UnityEngine;
namespace AllGame.SinkingStar{
 [ExecuteAlways,DisallowMultipleComponent,RequireComponent(typeof(MeshRenderer))]
 public sealed class OverworldInstance:MonoBehaviour{
  [SerializeField] private Color _originalTint=Color.white,_secondTint=Color.white;
  [SerializeField] private int _entityOffset,_paintOffset=-1;
  [SerializeField] private Vector4 _irradianceRect;
  public void SetSource(int offset,Color a,Color b,int paint,Vector4 rect){_entityOffset=offset;_originalTint=a;_secondTint=b;_paintOffset=paint;_irradianceRect=rect;Apply();}
  private void OnEnable()=>Apply();private void OnValidate()=>Apply();
  private void Apply(){var r=GetComponent<MeshRenderer>();if(!r)return;var b=new MaterialPropertyBlock();r.GetPropertyBlock(b);b.SetVector("_EntityA",(Vector4)_originalTint);b.SetVector("_EntityB",(Vector4)_secondTint);b.SetFloat("_PaintBase",_paintOffset);b.SetVector("_IrrRect",_irradianceRect);r.SetPropertyBlock(b);}
 }
}
