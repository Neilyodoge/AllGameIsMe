using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Static study meshes and colour textures recovered from the local build.</summary>
    public sealed class RaidVisualCatalog : ScriptableObject
    {
        [SerializeField] private Mesh[] championMeshes = new Mesh[6];
        [SerializeField] private Texture2D[] championTextures = new Texture2D[6];
        [SerializeField] private Mesh[] enemyMeshes = new Mesh[13];
        [SerializeField] private Texture2D[] enemyTextures = new Texture2D[13];
        [SerializeField] private bool[] enemyZUp = new bool[13];
        [SerializeField] private Mesh beatriceManeaterMesh;
        [SerializeField] private Texture2D beatriceManeaterTexture;
        [SerializeField] private Mesh beatriceLotusMesh;
        [SerializeField] private Texture2D beatriceLotusTexture;
        [SerializeField] private Mesh arrowMesh;
        [SerializeField] private Mesh circleMesh;
        [SerializeField] private Texture2D arrowTexture;
        [SerializeField] private Texture2D fireballTexture;
        [SerializeField] private Texture2D telegraphTexture;
        [SerializeField] private Texture2D portalTexture;
        [SerializeField] private Texture2D uiPanelTexture;
        [SerializeField] private Texture2D uiButtonTexture;
        [SerializeField] private Texture2D uiButtonHoverTexture;
        [SerializeField] private Texture2D uiButtonDisabledTexture;
        [SerializeField] private Texture2D enemyHealthFrameTexture;
        [SerializeField] private Texture2D enemyHealthFillTexture;

        private static RaidVisualCatalog cached;
        public static RaidVisualCatalog Instance => cached != null ? cached :
            cached = Resources.Load<RaidVisualCatalog>("RaidVisualCatalog");

        public void Assign(Mesh[] champions, Texture2D[] championMaps,
            Mesh[] enemies, Texture2D[] enemyMaps, bool[] zUp,
            Mesh maneaterMesh, Texture2D maneaterTexture,
            Mesh lotusMesh, Texture2D lotusTexture)
        {
            championMeshes = champions;
            championTextures = championMaps;
            enemyMeshes = enemies;
            enemyTextures = enemyMaps;
            enemyZUp = zUp;
            beatriceManeaterMesh = maneaterMesh;
            beatriceManeaterTexture = maneaterTexture;
            beatriceLotusMesh = lotusMesh;
            beatriceLotusTexture = lotusTexture;
        }

        public void AssignPresentation(Mesh arrow, Mesh circle, Texture2D arrowMap,
            Texture2D fireball, Texture2D telegraph, Texture2D portal,
            Texture2D panel, Texture2D button, Texture2D buttonHover,
            Texture2D buttonDisabled, Texture2D healthFrame,
            Texture2D healthFill)
        {
            arrowMesh = arrow;
            circleMesh = circle;
            arrowTexture = arrowMap;
            fireballTexture = fireball;
            telegraphTexture = telegraph;
            portalTexture = portal;
            uiPanelTexture = panel;
            uiButtonTexture = button;
            uiButtonHoverTexture = buttonHover;
            uiButtonDisabledTexture = buttonDisabled;
            enemyHealthFrameTexture = healthFrame;
            enemyHealthFillTexture = healthFill;
        }

        public Mesh BeatriceManeaterMesh => beatriceManeaterMesh;
        public Texture2D BeatriceManeaterTexture => beatriceManeaterTexture;
        public Mesh BeatriceLotusMesh => beatriceLotusMesh;
        public Texture2D BeatriceLotusTexture => beatriceLotusTexture;
        public Mesh ArrowMesh => arrowMesh;
        public Mesh CircleMesh => circleMesh;
        public Texture2D ArrowTexture => arrowTexture;
        public Texture2D FireballTexture => fireballTexture;
        public Texture2D TelegraphTexture => telegraphTexture;
        public Texture2D PortalTexture => portalTexture;
        public Texture2D UiPanelTexture => uiPanelTexture;
        public Texture2D UiButtonTexture => uiButtonTexture;
        public Texture2D UiButtonHoverTexture => uiButtonHoverTexture;
        public Texture2D UiButtonDisabledTexture => uiButtonDisabledTexture;
        public Texture2D EnemyHealthFrameTexture => enemyHealthFrameTexture;
        public Texture2D EnemyHealthFillTexture => enemyHealthFillTexture;

        public Mesh ChampionMesh(RaidChampion champion)
        {
            int index = (int)champion;
            return index >= 0 && index < championMeshes.Length ? championMeshes[index] : null;
        }

        public Texture2D ChampionTexture(RaidChampion champion)
        {
            int index = (int)champion;
            return index >= 0 && index < championTextures.Length ? championTextures[index] : null;
        }

        public Mesh EnemyMesh(RaidEnemy.Kind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < enemyMeshes.Length ? enemyMeshes[index] : null;
        }

        public Texture2D EnemyTexture(RaidEnemy.Kind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < enemyTextures.Length ? enemyTextures[index] : null;
        }

        public bool EnemyNeedsZUp(RaidEnemy.Kind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < enemyZUp.Length && enemyZUp[index];
        }

        public static void FitMesh(Transform visual, Mesh mesh, bool zUp,
            float desiredHeight, float maxWidth)
        {
            MeshFilter filter = visual.GetComponent<MeshFilter>();
            if (filter == null)
                filter = visual.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            Quaternion rotation = zUp ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;
            Bounds bounds = mesh.bounds;
            Vector3 size = zUp ? new Vector3(bounds.size.x, bounds.size.z, bounds.size.y) :
                bounds.size;
            float horizontal = Mathf.Max(size.x, size.z);
            float scale = Mathf.Min(desiredHeight / Mathf.Max(size.y, 0.001f),
                maxWidth / Mathf.Max(horizontal, 0.001f));
            visual.localRotation = rotation;
            visual.localScale = Vector3.one * scale;
            Vector3 position = -(rotation * bounds.center) * scale;
            position.y -= (desiredHeight - size.y * scale) * 0.5f;
            visual.localPosition = position;
        }
    }
}
