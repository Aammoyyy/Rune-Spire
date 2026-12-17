using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RunaSpire
{
    public static class VisualFactory
    {
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> TextureCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static Font _cachedFont;
        private static Material _cachedTrailMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            MaterialCache.Clear();
            TextureCache.Clear();
            SpriteCache.Clear();
            _cachedFont = null;
            _cachedTrailMaterial = null;
        }

        public static Texture2D LoadKenneyTexture(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;
            if (TextureCache.TryGetValue(relativePath, out var cached)) return cached;
            var tex = Resources.Load<Texture2D>("Kenney/" + relativePath);
            TextureCache[relativePath] = tex;
            return tex;
        }

        public static Sprite LoadKenneySprite(string iconName) => LoadKenneySpritePath("Icons/" + iconName);

        public static Sprite LoadKenneySpritePath(string relativePath, Vector4 border = default)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;
            string key = border == Vector4.zero ? relativePath : $"{relativePath}|{border.x:0}";
            if (SpriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = LoadKenneyTexture(relativePath);
            if (tex == null) return null;
            var sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            SpriteCache[key] = sp;
            return sp;
        }

        public static void ApplyKenneyUiSprite(Image img, string relativePath, float borderPx = 14f)
        {
            if (img == null) return;
            var sp = LoadKenneySpritePath(relativePath, new Vector4(borderPx, borderPx, borderPx, borderPx));
            if (sp == null) return;
            img.sprite = sp;
            img.type = Image.Type.Sliced;
        }

        public static Shader GetSafeLitShader()
        {
            return Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        }

        public static Font GetBuiltinFont()
        {
            if (_cachedFont == null)
            {
                _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                    ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return _cachedFont;
        }

        public static Material CreateMaterial(Color baseColor, float emissionIntensity = 0f)
        {
            Color32 c32 = baseColor;
            int emKey = Mathf.RoundToInt(emissionIntensity * 100f);
            string key = $"{c32.r}_{c32.g}_{c32.b}_{c32.a}_{emKey}";
            if (MaterialCache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var shader = GetSafeLitShader();
            var mat = new Material(shader);
            mat.color = baseColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);

            if (emissionIntensity > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", baseColor * emissionIntensity);
                }
            }

            MaterialCache[key] = mat;
            return mat;
        }

        private static Material CreateFadeMaterial(Color color)
        {
            var shader = Shader.Find("Sprites/Default") ?? GetSafeLitShader();
            var mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            return mat;
        }

        private static GameObject InstantiateCharacterModel(
            string modelName,
            Transform parent,
            string rootName,
            Color bodyCol,
            Color trimCol,
            Color accentCol,
            Color glowCol,
            float glowEmission,
            out Renderer glowRenderer)
        {
            glowRenderer = null;
            var prefab = Resources.Load<GameObject>("Models/" + modelName);
            if (prefab == null) return null;

            var root = new GameObject(rootName);
            if (parent != null) root.transform.SetParent(parent, false);

            var inst = Object.Instantiate(prefab, root.transform, false);
            inst.name = modelName;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            foreach (var col in inst.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(col);
            }

            var bodyMat = CreateMaterial(bodyCol);
            var trimMat = CreateMaterial(trimCol);
            var accentMat = CreateMaterial(accentCol, 0.2f);
            var glowMat = CreateMaterial(glowCol, glowEmission);

            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                if (n.IndexOf("Glow", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    r.sharedMaterial = glowMat;
                    if (glowRenderer == null) glowRenderer = r;
                }
                else if (n.IndexOf("Accent", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    r.sharedMaterial = accentMat;
                }
                else if (n.IndexOf("Trim", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    r.sharedMaterial = trimMat;
                }
                else
                {
                    r.sharedMaterial = bodyMat;
                }
            }

            inst.AddComponent<CharacterMotionAnim>();
            return root;
        }

        public static GameObject CreateEnemyVisual(EnemyId id, Transform parent, out Renderer glowRenderer)
        {
            var def = GameCatalog.GetEnemy(id);
            Color baseCol = def != null ? def.Color : new Color(0.8f, 0.3f, 0.3f);
            switch (id)
            {
                case EnemyId.Rusher:
                    return InstantiateCharacterModel(
                        "Enemy_Rusher", parent, "EnemyVisual",
                        baseCol, new Color(0.18f, 0.12f, 0.14f), new Color(0.85f, 0.78f, 0.68f),
                        new Color(1f, 0.9f, 0.2f), 2.2f, out glowRenderer);
                case EnemyId.Archer:
                    return InstantiateCharacterModel(
                        "Enemy_Archer", parent, "EnemyVisual",
                        baseCol, new Color(0.24f, 0.18f, 0.12f), new Color(0.55f, 0.22f, 0.16f),
                        new Color(1f, 0.88f, 0.35f), 1.8f, out glowRenderer);
                case EnemyId.Golem:
                    return InstantiateCharacterModel(
                        "Enemy_Golem", parent, "EnemyVisual",
                        baseCol, new Color(0.22f, 0.24f, 0.3f), new Color(0.36f, 0.42f, 0.54f),
                        new Color(1f, 0.35f, 0.2f), 2.4f, out glowRenderer);
                case EnemyId.BossWarden:
                    return InstantiateCharacterModel(
                        "Enemy_BossWarden", parent, "BossVisual",
                        baseCol, new Color(0.16f, 0.14f, 0.22f), new Color(0.75f, 0.55f, 0.22f),
                        new Color(1f, 0.32f, 0.15f), 2.6f, out glowRenderer);
                default:
                    glowRenderer = null;
                    return null;
            }
        }

        public static GameObject CreatePlayerVisual(Transform parent = null, CharacterDef character = null)
        {
            Color bodyCol = character != null ? character.BodyColor : new Color(0.18f, 0.24f, 0.36f);
            Color visorCol = character != null ? character.VisorColor : new Color(0.25f, 0.92f, 1f);
            Color cloakCol = character != null ? character.CloakColor : new Color(0.12f, 0.45f, 0.75f);
            Color trimCol = new Color(bodyCol.r * 0.55f, bodyCol.g * 0.55f, bodyCol.b * 0.55f);

            string modelName = "Player_Vanguard";
            if (character != null)
            {
                if (character.Id == CharacterId.Shadowblade) modelName = "Player_Shadowblade";
                else if (character.Id == CharacterId.Arcanist) modelName = "Player_Arcanist";
            }

            var loaded = InstantiateCharacterModel(modelName, parent, "PlayerVisual", bodyCol, trimCol, cloakCol, visorCol, 2.2f, out _);
            if (loaded != null) return loaded;

            var root = new GameObject("PlayerVisual");
            if (parent != null) root.transform.SetParent(parent, false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.75f, 0.9f, 0.75f);
            body.GetComponent<Renderer>().sharedMaterial = CreateMaterial(bodyCol);

            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Visor";
            Object.Destroy(visor.GetComponent<Collider>());
            visor.transform.SetParent(root.transform, false);
            visor.transform.localPosition = new Vector3(0f, 1.38f, 0.32f);
            visor.transform.localScale = new Vector3(0.45f, 0.16f, 0.22f);
            visor.GetComponent<Renderer>().sharedMaterial = CreateMaterial(visorCol, 2.2f);

            var cloak = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cloak.name = "Cloak";
            Object.Destroy(cloak.GetComponent<Collider>());
            cloak.transform.SetParent(root.transform, false);
            cloak.transform.localPosition = new Vector3(0f, 0.75f, -0.32f);
            cloak.transform.localScale = new Vector3(0.6f, 0.95f, 0.16f);
            cloak.GetComponent<Renderer>().sharedMaterial = CreateMaterial(cloakCol, 0.4f);

            return root;
        }

        public static GameObject CreateHeldWeapon(WeaponId weaponId, Transform parent)
        {
            var root = new GameObject("HeldWeapon");
            if (parent != null) root.transform.SetParent(parent, false);
            var def = GameCatalog.GetWeapon(weaponId);
            Color accent = def != null ? def.AccentColor : new Color(0.25f, 0.92f, 1f);
            var handleMat = CreateMaterial(new Color(0.18f, 0.16f, 0.22f));
            var bladeMat = CreateMaterial(accent, 2.0f);

            if (weaponId == WeaponId.TwinRuneblades)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var bladeRoot = new GameObject(side < 0 ? "LeftBlade" : "RightBlade");
                    bladeRoot.transform.SetParent(root.transform, false);
                    bladeRoot.transform.localPosition = new Vector3(side * 0.46f, 0.92f, 0.28f);
                    bladeRoot.transform.localRotation = Quaternion.Euler(28f, side * -12f, side * 14f);

                    var hilt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.Destroy(hilt.GetComponent<Collider>());
                    hilt.transform.SetParent(bladeRoot.transform, false);
                    hilt.transform.localPosition = new Vector3(0f, 0f, -0.06f);
                    hilt.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    hilt.transform.localScale = new Vector3(0.06f, 0.14f, 0.06f);
                    hilt.GetComponent<Renderer>().sharedMaterial = handleMat;

                    var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.Destroy(blade.GetComponent<Collider>());
                    blade.transform.SetParent(bladeRoot.transform, false);
                    blade.transform.localPosition = new Vector3(0f, 0f, 0.34f);
                    blade.transform.localScale = new Vector3(0.05f, 0.09f, 0.68f);
                    blade.GetComponent<Renderer>().sharedMaterial = bladeMat;
                }
            }
            else
            {
                var staffRoot = new GameObject("AstralStaff");
                staffRoot.transform.SetParent(root.transform, false);
                staffRoot.transform.localPosition = new Vector3(0.48f, 1.0f, 0.26f);
                staffRoot.transform.localRotation = Quaternion.Euler(14f, 0f, -8f);

                var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.Destroy(shaft.GetComponent<Collider>());
                shaft.transform.SetParent(staffRoot.transform, false);
                shaft.transform.localPosition = Vector3.zero;
                shaft.transform.localScale = new Vector3(0.07f, 0.85f, 0.07f);
                shaft.GetComponent<Renderer>().sharedMaterial = handleMat;

                var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(orb.GetComponent<Collider>());
                orb.transform.SetParent(staffRoot.transform, false);
                orb.transform.localPosition = new Vector3(0f, 0.94f, 0f);
                orb.transform.localScale = Vector3.one * 0.26f;
                orb.GetComponent<Renderer>().sharedMaterial = bladeMat;
            }

            return root;
        }

        public static GameObject CreateArenaBox(float size, Transform parent = null)
        {
            var arena = new GameObject("ArenaBox");
            if (parent != null) arena.transform.SetParent(parent, false);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(arena.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.25f, 0f);
            floor.transform.localScale = new Vector3(size, 0.5f, size);
            floor.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.1f, 0.11f, 0.15f));

            float half = size * 0.5f;
            float wallHeight = 2.4f;
            float wallThickness = 1.0f;
            var wallMat = CreateMaterial(new Color(0.18f, 0.2f, 0.27f));

            CreateWall("Wall_North", arena.transform, new Vector3(0f, wallHeight * 0.5f, half + wallThickness * 0.5f), new Vector3(size + wallThickness * 2f, wallHeight, wallThickness), wallMat);
            CreateWall("Wall_South", arena.transform, new Vector3(0f, wallHeight * 0.5f, -half - wallThickness * 0.5f), new Vector3(size + wallThickness * 2f, wallHeight, wallThickness), wallMat);
            CreateWall("Wall_East", arena.transform, new Vector3(half + wallThickness * 0.5f, wallHeight * 0.5f, 0f), new Vector3(wallThickness, wallHeight, size), wallMat);
            CreateWall("Wall_West", arena.transform, new Vector3(-half - wallThickness * 0.5f, wallHeight * 0.5f, 0f), new Vector3(wallThickness, wallHeight, size), wallMat);

            DecorateArenaWithKenneyProps(arena.transform, size);

            return arena;
        }

        private static void DecorateArenaWithKenneyProps(Transform arena, float size)
        {
            var propsRoot = new GameObject("KenneyProps");
            propsRoot.transform.SetParent(arena, false);
            float half = size * 0.5f;
            float edge = half - 0.85f;

            // Center floor magic rune decal (Kenney particle texture)
            var runeTex = LoadKenneyTexture("Particles/magic_05");
            if (runeTex != null)
            {
                var decal = GameObject.CreatePrimitive(PrimitiveType.Quad);
                decal.name = "FloorRuneDecal";
                Object.Destroy(decal.GetComponent<Collider>());
                decal.transform.SetParent(propsRoot.transform, false);
                decal.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                decal.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                decal.transform.localScale = Vector3.one * (size * 0.36f);
                var mat = CreateFadeMaterial(new Color(0.32f, 0.78f, 1f, 0.24f));
                mat.mainTexture = runeTex;
                decal.GetComponent<Renderer>().sharedMaterial = mat;
            }

            // 4 corner obelisks + candle clusters
            float[] signs = { -1f, 1f };
            foreach (float sx in signs)
            {
                foreach (float sz in signs)
                {
                    TrySpawnProp("Graveyard/pillar-obelisk", propsRoot.transform, new Vector3(sx * edge, 0f, sz * edge), 0f, 1.45f);
                    TrySpawnProp("Graveyard/candle-multiple", propsRoot.transform, new Vector3(sx * (edge - 1.15f), 0f, sz * (edge - 0.35f)), 0f, 1.3f);
                }
            }

            // Perimeter columns & north focal altar + banners
            float mid = half * 0.45f;
            TrySpawnProp("Dungeon/column", propsRoot.transform, new Vector3(-mid, 0f, edge), 0f, 1.55f);
            TrySpawnProp("Dungeon/column", propsRoot.transform, new Vector3(mid, 0f, edge), 0f, 1.55f);
            TrySpawnProp("Dungeon/column", propsRoot.transform, new Vector3(-mid, 0f, -edge), 180f, 1.55f);
            TrySpawnProp("Dungeon/column", propsRoot.transform, new Vector3(mid, 0f, -edge), 180f, 1.55f);
            TrySpawnProp("Dungeon/column", propsRoot.transform, new Vector3(edge, 0f, -mid), -90f, 1.55f);
            TrySpawnProp("Dungeon/column", propsRoot.transform, new Vector3(edge, 0f, mid), -90f, 1.55f);
            TrySpawnProp("Dungeon/column", propsRoot.transform, new Vector3(-edge, 0f, -mid), 90f, 1.55f);
            TrySpawnProp("Dungeon/column", propsRoot.transform, new Vector3(-edge, 0f, mid), 90f, 1.55f);

            TrySpawnProp("Graveyard/altar-stone", propsRoot.transform, new Vector3(0f, 0f, edge - 0.1f), 180f, 1.25f);
            TrySpawnProp("Castle/flag-banner-long", propsRoot.transform, new Vector3(-2.6f, 0f, edge + 0.15f), 180f, 1.5f);
            TrySpawnProp("Castle/flag-banner-long", propsRoot.transform, new Vector3(2.6f, 0f, edge + 0.15f), 180f, 1.5f);

            // Corner clutter (purely decorative, outside main combat lane)
            TrySpawnProp("Dungeon/barrel", propsRoot.transform, new Vector3(-edge + 0.6f, 0f, -edge + 1.4f), 25f, 1.25f);
            TrySpawnProp("Dungeon/chest", propsRoot.transform, new Vector3(edge - 0.7f, 0f, -edge + 1.3f), -135f, 1.25f);
            TrySpawnProp("Dungeon/rocks", propsRoot.transform, new Vector3(-edge + 0.8f, 0f, edge - 1.5f), 40f, 1.35f);
            TrySpawnProp("Dungeon/stones", propsRoot.transform, new Vector3(edge - 0.9f, 0f, edge - 1.5f), -30f, 1.35f);

            // Outer cliffside nature backdrop (outside walls so combat space stays unobstructed)
            float outer = half + 3.2f;
            TrySpawnProp("Nature/tree_pine_tall", propsRoot.transform, new Vector3(-outer, -0.2f, outer - 1.5f), 15f, 2.4f);
            TrySpawnProp("Nature/tree_pine", propsRoot.transform, new Vector3(outer, -0.2f, outer - 1.0f), -45f, 2.2f);
            TrySpawnProp("Nature/tree_pine_tall", propsRoot.transform, new Vector3(-outer - 0.8f, -0.2f, 1.5f), 60f, 2.5f);
            TrySpawnProp("Nature/tree_pine", propsRoot.transform, new Vector3(outer + 0.8f, -0.2f, -2.0f), 120f, 2.3f);
            TrySpawnProp("Nature/rock_large", propsRoot.transform, new Vector3(-outer + 0.5f, -0.2f, -outer + 2.5f), 30f, 2.4f);
            TrySpawnProp("Nature/cliff_rock", propsRoot.transform, new Vector3(outer - 0.5f, -0.4f, outer + 0.6f), 180f, 2.6f);
            TrySpawnProp("Nature/cliff_rock", propsRoot.transform, new Vector3(-3.5f, -0.4f, outer + 1.2f), 90f, 2.4f);
            TrySpawnProp("Nature/rock_large", propsRoot.transform, new Vector3(4.5f, -0.2f, outer + 0.8f), -70f, 2.2f);
        }

        private static GameObject TrySpawnProp(string relPath, Transform parent, Vector3 localPos, float yaw, float scale)
        {
            var prefab = Resources.Load<GameObject>("Kenney/Props/" + relPath);
            if (prefab == null) return null;
            var inst = Object.Instantiate(prefab, parent);
            inst.name = relPath;
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one * scale;
            foreach (var col in inst.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(col);
            }
            return inst;
        }

        public static GameObject CreateRewardChestVisual(Vector3 worldPos)
        {
            var root = new GameObject("RewardChest");
            root.transform.position = worldPos;

            var chest = TrySpawnProp("Dungeon/chest", root.transform, Vector3.zero, 180f, 1.85f);
            if (chest == null)
            {
                var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(fallback.GetComponent<Collider>());
                fallback.transform.SetParent(root.transform, false);
                fallback.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                fallback.transform.localScale = new Vector3(1.2f, 0.9f, 0.9f);
                fallback.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(1f, 0.78f, 0.2f), 1.6f);
            }

            // Golden floor rune ring
            var runeTex = LoadKenneyTexture("Particles/magic_02") ?? LoadKenneyTexture("Particles/circle_05");
            if (runeTex != null)
            {
                var decal = GameObject.CreatePrimitive(PrimitiveType.Quad);
                decal.name = "ChestRune";
                Object.Destroy(decal.GetComponent<Collider>());
                decal.transform.SetParent(root.transform, false);
                decal.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                decal.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                decal.transform.localScale = Vector3.one * 3.0f;
                var mat = CreateFadeMaterial(new Color(1f, 0.84f, 0.28f, 0.72f));
                mat.mainTexture = runeTex;
                decal.GetComponent<Renderer>().sharedMaterial = mat;
            }

            // Floating golden beacon above chest
            var beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beacon.name = "RewardBeacon";
            Object.Destroy(beacon.GetComponent<Collider>());
            beacon.transform.SetParent(root.transform, false);
            beacon.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            beacon.transform.localScale = Vector3.one * 0.28f;
            beacon.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(1f, 0.85f, 0.25f), 2.8f);

            return root;
        }

        public static GameObject CreateShopPedestalVisual(Vector3 worldPos)
        {
            var root = new GameObject("ShopPedestal");
            root.transform.position = worldPos;

            var altar = TrySpawnProp("Graveyard/altar-stone", root.transform, Vector3.zero, 180f, 1.55f);
            if (altar == null)
            {
                var fallback = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.Destroy(fallback.GetComponent<Collider>());
                fallback.transform.SetParent(root.transform, false);
                fallback.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                fallback.transform.localScale = new Vector3(1.4f, 0.5f, 1.4f);
                fallback.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.35f, 0.85f, 1f), 1.6f);
            }
            else
            {
                TrySpawnProp("Graveyard/lantern-candle", root.transform, new Vector3(-1.35f, 0f, 0.25f), 15f, 1.4f);
                TrySpawnProp("Graveyard/lantern-candle", root.transform, new Vector3(1.35f, 0f, 0.25f), -15f, 1.4f);
                TrySpawnProp("Graveyard/candle-multiple", root.transform, new Vector3(0f, 0f, -0.85f), 0f, 1.25f);
            }

            // Cyan sanctuary floor rune
            var runeTex = LoadKenneyTexture("Particles/magic_01") ?? LoadKenneyTexture("Particles/circle_05");
            if (runeTex != null)
            {
                var decal = GameObject.CreatePrimitive(PrimitiveType.Quad);
                decal.name = "ShopRune";
                Object.Destroy(decal.GetComponent<Collider>());
                decal.transform.SetParent(root.transform, false);
                decal.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                decal.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                decal.transform.localScale = Vector3.one * 3.8f;
                var mat = CreateFadeMaterial(new Color(0.3f, 0.88f, 1f, 0.62f));
                mat.mainTexture = runeTex;
                decal.GetComponent<Renderer>().sharedMaterial = mat;
            }

            // Floating arcane orb above altar
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "ShopOrb";
            Object.Destroy(orb.GetComponent<Collider>());
            orb.transform.SetParent(root.transform, false);
            orb.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            orb.transform.localScale = Vector3.one * 0.32f;
            orb.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.32f, 0.9f, 1f), 2.8f);

            return root;
        }

        private static void CreateWall(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = mat;
            wall.AddComponent<WallMarker>();
        }

        public static void SpawnTelegraphDisc(Vector3 pos, float radius, float duration, Color color)
        {
            var root = new GameObject("TelegraphDisc");
            root.transform.position = new Vector3(pos.x, 0.03f, pos.z);

            var outer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(outer.GetComponent<Collider>());
            outer.transform.SetParent(root.transform, false);
            outer.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
            var outerColor = new Color(color.r, color.g, color.b, 0.22f);
            outer.GetComponent<Renderer>().material = CreateFadeMaterial(outerColor);

            var fill = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(fill.GetComponent<Collider>());
            fill.transform.SetParent(root.transform, false);
            fill.transform.localPosition = new Vector3(0f, 0.005f, 0f);
            fill.transform.localScale = new Vector3(0.05f, 0.01f, 0.05f);
            var fillColor = new Color(color.r, color.g, color.b, 0.55f);
            fill.GetComponent<Renderer>().material = CreateFadeMaterial(fillColor);

            var anim = root.AddComponent<TelegraphAnim>();
            anim.InitDisc(fill.transform, radius * 2f, duration);
        }

        public static void SpawnTelegraphRect(Vector3 pos, Quaternion rot, Vector2 size, float duration, Color color)
        {
            var root = new GameObject("TelegraphRect");
            root.transform.position = new Vector3(pos.x, 0.03f, pos.z);
            root.transform.rotation = rot;

            var outer = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(outer.GetComponent<Collider>());
            outer.transform.SetParent(root.transform, false);
            outer.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            outer.transform.localScale = new Vector3(size.x, size.y, 1f);
            outer.GetComponent<Renderer>().material = CreateFadeMaterial(new Color(color.r, color.g, color.b, 0.22f));

            var fill = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(fill.GetComponent<Collider>());
            fill.transform.SetParent(root.transform, false);
            fill.transform.localPosition = new Vector3(0f, 0.005f, 0f);
            fill.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            fill.transform.localScale = new Vector3(size.x, 0.02f, 1f);
            fill.GetComponent<Renderer>().material = CreateFadeMaterial(new Color(color.r, color.g, color.b, 0.55f));

            var anim = root.AddComponent<TelegraphAnim>();
            anim.InitRect(fill.transform, size, duration);
        }

        public static void SpawnFloatingText(Vector3 worldPos, string text, Color color)
        {
            var go = new GameObject("FloatingText");
            go.transform.position = worldPos + Vector3.up * 1.4f;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(200f, 60f);
            rt.localScale = Vector3.one * 0.015f;

            var textGo = new GameObject("Label");
            textGo.transform.SetParent(go.transform, false);
            var uiText = textGo.AddComponent<Text>();
            uiText.font = GetBuiltinFont();
            uiText.text = text;
            uiText.fontSize = 32;
            uiText.fontStyle = FontStyle.Bold;
            uiText.alignment = TextAnchor.MiddleCenter;
            uiText.color = color;
            uiText.horizontalOverflow = HorizontalWrapMode.Overflow;
            uiText.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = textGo.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            var popup = go.AddComponent<FloatingTextPopup>();
            popup.Init(uiText);
        }

        public static void SpawnHitBurst(Vector3 pos, Color color, float radius = 0.6f)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "HitBurst";
            Object.Destroy(sphere.GetComponent<Collider>());
            sphere.transform.position = pos;
            sphere.transform.localScale = Vector3.one * (radius * 0.4f);
            var mat = CreateFadeMaterial(new Color(color.r, color.g, color.b, 0.75f));
            sphere.GetComponent<Renderer>().material = mat;

            var burst = sphere.AddComponent<HitBurstAnim>();
            burst.Init(mat, radius, 0.22f);

            // Layered Kenney transparent particle flare
            var tex = LoadKenneyTexture(radius >= 1.0f ? "Particles/spark_04" : "Particles/star_07");
            if (tex != null)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "HitFlareQuad";
                Object.Destroy(quad.GetComponent<Collider>());
                quad.transform.position = pos;
                var qMat = CreateFadeMaterial(new Color(color.r, color.g, color.b, 0.95f));
                qMat.mainTexture = tex;
                quad.GetComponent<Renderer>().material = qMat;
                var qAnim = quad.AddComponent<ParticleQuadAnim>();
                qAnim.Init(qMat, radius * 2.2f, 0.24f);
            }
        }

        public static void SpawnSlashArc(Vector3 origin, Vector3 forward, float radius, float arcDegrees, Color color, int comboIndex)
        {
            bool isHit3 = comboIndex == 2;
            float sweepDir = (comboIndex % 2 == 0) ? 1f : -1f;
            float duration = isHit3 ? 0.24f : 0.16f;
            float arc = isHit3 ? Mathf.Min(210f, arcDegrees * 1.45f) : arcDegrees;
            float innerR = radius * (isHit3 ? 0.42f : 0.52f);
            float outerR = radius * (isHit3 ? 1.12f : 0.98f);

            Vector3 flatFwd = new Vector3(forward.x, 0f, forward.z);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
            flatFwd.Normalize();
            Quaternion baseRot = Quaternion.LookRotation(flatFwd, Vector3.up);

            // Crisp blade arc ribbon
            CreateArcObject("SlashArc", origin + Vector3.up * 0.95f, baseRot, innerR, outerR, arc, color, duration, sweepDir, isHit3 ? 0.95f : 0.8f);

            // Sword-only Kenney slash texture overlays (distinct per combo step)
            Vector3 slashCenter = origin + flatFwd * (radius * 0.58f) + Vector3.up * 1.0f;
            float tilt = comboIndex == 0 ? 18f : (comboIndex == 1 ? -22f : 0f);
            Quaternion planeRot = baseRot * Quaternion.Euler(90f + tilt, 0f, sweepDir > 0f ? -35f : 35f);
            Color brightBlade = Color.Lerp(color, Color.white, 0.42f);

            if (!isHit3)
            {
                string slashTex = comboIndex == 0 ? "slash_01" : "slash_02";
                SpawnTexturedQuadFx(slashTex, slashCenter, planeRot, brightBlade, radius * 0.95f, radius * 1.55f, duration, false, sweepDir * 240f);
                SpawnTexturedQuadFx("spark_05", origin + flatFwd * (radius * 0.72f) + Vector3.up * 0.95f, Quaternion.identity, Color.white, 0.45f, 1.25f, 0.16f, true, sweepDir * 260f);
            }
            else
            {
                // Combo 3 finisher: X-cross dual blade slash + cleave scratch + ground shockwave
                Color coreCol = Color.Lerp(color, Color.white, 0.6f);
                CreateArcObject("SlashArcCore", origin + Vector3.up * 1.02f, baseRot, innerR * 1.15f, outerR * 1.18f, arc * 0.92f, coreCol, duration * 0.9f, -sweepDir, 1.0f);
                SpawnTexturedQuadFx("slash_03", slashCenter, baseRot * Quaternion.Euler(72f, 0f, -40f), coreCol, radius * 1.1f, radius * 1.85f, 0.24f, false, 290f);
                SpawnTexturedQuadFx("slash_04", slashCenter + Vector3.up * 0.08f, baseRot * Quaternion.Euler(108f, 0f, 40f), color, radius * 1.05f, radius * 1.75f, 0.24f, false, -290f);
                SpawnTexturedQuadFx("scratch_01", origin + flatFwd * (radius * 0.75f) + Vector3.up * 1.0f, Quaternion.identity, coreCol, 0.6f, 1.8f, 0.22f, true, 120f);
                SpawnTexturedQuadFx("spark_06", origin + flatFwd * (radius * 0.8f) + Vector3.up * 1.0f, Quaternion.identity, Color.white, 0.65f, 1.95f, 0.22f, true, -240f);
                SpawnShockwaveRing(origin + Vector3.up * 0.12f, radius * 1.08f, 0.24f, color, 0.22f);
            }
        }

        public static void SpawnSwordHitEffect(Vector3 pos, Color color, bool heavy)
        {
            Color hot = Color.Lerp(color, Color.white, 0.5f);
            float mult = heavy ? 1.45f : 1.0f;
            SpawnTexturedQuadFx("scratch_01", pos, Quaternion.identity, hot, 0.45f * mult, 1.45f * mult, 0.18f, true, Random.Range(-180f, 180f));
            SpawnTexturedQuadFx("spark_06", pos, Quaternion.identity, Color.white, 0.4f * mult, 1.6f * mult, 0.20f, true, Random.Range(-280f, 280f));
        }

        public static void SpawnStaffCastEffect(Vector3 pos, Vector3 aimDir, Color color, int comboIndex)
        {
            bool isHit3 = comboIndex == 2;
            Vector3 flatFwd = new Vector3(aimDir.x, 0f, aimDir.z);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
            Quaternion faceAim = Quaternion.LookRotation(flatFwd.normalized, Vector3.up);

            Color arcaneCore = Color.Lerp(color, new Color(1f, 0.72f, 1f), 0.4f);
            string runeTex = isHit3 ? "magic_03" : (comboIndex == 0 ? "magic_01" : "magic_02");
            float runeSize = isHit3 ? 1.85f : 1.25f;
            SpawnTexturedQuadFx(runeTex, pos, faceAim, arcaneCore, runeSize * 0.45f, runeSize, isHit3 ? 0.28f : 0.20f, false, isHit3 ? 320f : 210f);
            SpawnTexturedQuadFx(isHit3 ? "star_08" : "flare_01", pos, Quaternion.identity, Color.white, 0.35f, isHit3 ? 1.65f : 1.05f, 0.18f, true, -240f);
            if (isHit3)
            {
                SpawnShockwaveRing(pos, 1.15f, 0.22f, arcaneCore, 0.3f);
            }
        }

        public static void AttachStaffBoltHalo(GameObject projGo, Color color, bool isHit3)
        {
            if (projGo == null) return;
            var tex = LoadKenneyTexture(isHit3 ? "Particles/magic_02" : "Particles/twirl_01");
            if (tex == null) return;

            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            halo.name = "StaffBoltHalo";
            Object.Destroy(halo.GetComponent<Collider>());
            halo.transform.SetParent(projGo.transform, false);
            halo.transform.localPosition = Vector3.zero;
            var mat = CreateFadeMaterial(new Color(color.r, color.g, color.b, 0.92f));
            mat.mainTexture = tex;
            var mr = halo.GetComponent<Renderer>();
            mr.material = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var spin = halo.AddComponent<SpinBillboardFx>();
            spin.Init(mat, isHit3 ? 2.6f : 2.1f, isHit3 ? 420f : 300f);

            if (isHit3)
            {
                var starTex = LoadKenneyTexture("Particles/star_08");
                if (starTex != null)
                {
                    var core = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    core.name = "StaffBoltStar";
                    Object.Destroy(core.GetComponent<Collider>());
                    core.transform.SetParent(projGo.transform, false);
                    core.transform.localPosition = Vector3.zero;
                    var cMat = CreateFadeMaterial(new Color(1f, 0.92f, 1f, 0.95f));
                    cMat.mainTexture = starTex;
                    var cmr = core.GetComponent<Renderer>();
                    cmr.material = cMat;
                    cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var cSpin = core.AddComponent<SpinBillboardFx>();
                    cSpin.Init(cMat, 2.2f, -360f);
                }
            }
        }

        public static void SpawnStaffImpactEffect(Vector3 pos, Color color, bool heavy)
        {
            Color arcane = Color.Lerp(color, new Color(1f, 0.78f, 1f), 0.35f);
            float mult = heavy ? 1.45f : 1.0f;
            SpawnTexturedQuadFx("magic_02", pos, Quaternion.Euler(90f, 0f, 0f), arcane, 0.5f * mult, 1.85f * mult, 0.26f, false, 240f);
            SpawnTexturedQuadFx("twirl_02", pos, Quaternion.identity, color, 0.45f * mult, 1.7f * mult, 0.24f, true, -320f);
            SpawnTexturedQuadFx("star_08", pos, Quaternion.identity, Color.white, 0.4f * mult, 1.55f * mult, 0.22f, true, 200f);
        }

        public static void SpawnMuzzleCast(Vector3 pos, Color color, float scale = 0.55f)
        {
            SpawnShockwaveRing(pos, scale, 0.16f, Color.Lerp(color, Color.white, 0.4f), 0.35f);
            SpawnHitBurst(pos, color, scale * 0.55f);
        }

        private static void SpawnTexturedQuadFx(string particleName, Vector3 pos, Quaternion rot, Color color, float startScale, float endScale, float duration, bool billboard, float spinDegPerSec)
        {
            var tex = LoadKenneyTexture("Particles/" + particleName);
            if (tex == null) return;
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Fx_" + particleName;
            Object.Destroy(quad.GetComponent<Collider>());
            quad.transform.position = pos;
            quad.transform.rotation = rot;
            var mat = CreateFadeMaterial(new Color(color.r, color.g, color.b, 0.96f));
            mat.mainTexture = tex;
            var mr = quad.GetComponent<Renderer>();
            mr.material = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var anim = quad.AddComponent<TexturedQuadFxAnim>();
            anim.Init(mat, rot, startScale, endScale, duration, billboard, spinDegPerSec);
        }

        public static void AttachProjectileTrail(GameObject projGo, Color color, float width = 0.28f, float time = 0.18f)
        {
            var trail = projGo.AddComponent<TrailRenderer>();
            trail.time = time;
            trail.startWidth = width;
            trail.endWidth = 0.02f;
            trail.minVertexDistance = 0.08f;
            trail.numCapVertices = 2;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            if (_cachedTrailMaterial == null)
            {
                _cachedTrailMaterial = CreateFadeMaterial(Color.white);
            }
            trail.sharedMaterial = _cachedTrailMaterial;

            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.Lerp(color, Color.white, 0.45f), 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            trail.colorGradient = grad;
        }

        public static void SpawnWhirlwindVfx(Transform followTarget, float radius, float duration, Color color)
        {
            var root = new GameObject("WhirlwindVfx");
            root.transform.position = followTarget.position + Vector3.up * 0.9f;

            var mats = new List<Material>();
            var meshes = new List<Mesh>();

            for (int i = 0; i < 2; i++)
            {
                var blade = new GameObject($"WhirlBlade_{i}");
                blade.transform.SetParent(root.transform, false);
                blade.transform.localRotation = Quaternion.Euler(0f, i * 180f, i == 0 ? 6f : -6f);
                var mesh = BuildArcMesh(radius * 0.35f, radius * 1.05f, 145f, 18);
                blade.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mat = CreateFadeMaterial(new Color(color.r, color.g, color.b, 0.85f));
                var mr = blade.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mats.Add(mat);
                meshes.Add(mesh);
            }

            var ringGo = new GameObject("WhirlRing");
            ringGo.transform.SetParent(root.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, -0.78f, 0f);
            var ringMesh = BuildArcMesh(radius * 0.82f, radius * 1.02f, 360f, 28);
            ringGo.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            Color ringCol = Color.Lerp(color, Color.white, 0.35f);
            var ringMat = CreateFadeMaterial(new Color(ringCol.r, ringCol.g, ringCol.b, 0.65f));
            var ringMr = ringGo.AddComponent<MeshRenderer>();
            ringMr.sharedMaterial = ringMat;
            ringMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mats.Add(ringMat);
            meshes.Add(ringMesh);

            var anim = root.AddComponent<WhirlwindVfxAnim>();
            anim.Init(followTarget, duration, mats, meshes);
        }

        public static void SpawnArcaneNovaVfx(Vector3 center, float radius, Color color)
        {
            Vector3 groundPos = new Vector3(center.x, 0.08f, center.z);
            SpawnShockwaveRing(groundPos, radius * 1.15f, 0.36f, color, 0.28f);
            SpawnShockwaveRing(groundPos + Vector3.up * 0.06f, radius * 0.78f, 0.26f, Color.Lerp(color, Color.white, 0.55f), 0.32f);

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "ArcaneNovaPillar";
            Object.Destroy(pillar.GetComponent<Collider>());
            pillar.transform.position = groundPos + Vector3.up * 3.0f;
            pillar.transform.localScale = new Vector3(radius * 0.7f, 3.0f, radius * 0.7f);
            Color pillarCol = Color.Lerp(color, Color.white, 0.35f);
            var pillarMat = CreateFadeMaterial(new Color(pillarCol.r, pillarCol.g, pillarCol.b, 0.72f));
            var pillarMr = pillar.GetComponent<Renderer>();
            pillarMr.material = pillarMat;
            pillarMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pillar.AddComponent<PillarFlashAnim>().Init(pillarMat, radius * 0.7f, 0.36f);

            const int shardCount = 8;
            for (int i = 0; i < shardCount; i++)
            {
                float angle = (i * (360f / shardCount) + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Random.Range(0.25f, 0.6f), Mathf.Sin(angle)).normalized;
                var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = "NovaShard";
                Object.Destroy(shard.GetComponent<Collider>());
                shard.transform.position = groundPos + Vector3.up * 0.5f + dir * (radius * 0.2f);
                shard.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                shard.transform.localScale = new Vector3(0.16f, 0.16f, 0.75f);
                var sMat = CreateFadeMaterial(new Color(pillarCol.r, pillarCol.g, pillarCol.b, 0.9f));
                var sMr = shard.GetComponent<Renderer>();
                sMr.material = sMat;
                sMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                shard.AddComponent<ShardFlyAnim>().Init(sMat, dir, radius * 2.4f, 0.34f);
            }
        }

        public static void SpawnShockwaveRing(Vector3 pos, float maxRadius, float duration, Color color, float thicknessRatio = 0.25f)
        {
            var go = new GameObject("ShockwaveRing");
            go.transform.position = pos;
            float inner = Mathf.Clamp01(1f - thicknessRatio);
            var mesh = BuildArcMesh(inner, 1f, 360f, 28);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = CreateFadeMaterial(new Color(color.r, color.g, color.b, 0.85f));
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<ShockwaveRingAnim>().Init(mat, mesh, maxRadius, duration);
        }

        private static void CreateArcObject(string name, Vector3 pos, Quaternion baseRot, float innerR, float outerR, float arcDeg, Color color, float duration, float sweepDir, float alpha)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = baseRot;
            var mesh = BuildArcMesh(innerR, outerR, arcDeg, 16);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = CreateFadeMaterial(new Color(color.r, color.g, color.b, alpha));
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<SlashArcAnim>().Init(mat, mesh, baseRot, sweepDir, duration);
        }

        private static Mesh BuildArcMesh(float innerRadius, float outerRadius, float arcDegrees, int segments)
        {
            int segs = Mathf.Max(4, segments);
            int vertCount = (segs + 1) * 2;
            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new int[segs * 12];

            float halfRad = arcDegrees * 0.5f * Mathf.Deg2Rad;
            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float ang = Mathf.Lerp(-halfRad, halfRad, u);
                float sin = Mathf.Sin(ang);
                float cos = Mathf.Cos(ang);
                // Taper tips slightly for open arcs
                float tipFactor = arcDegrees >= 359f ? 1f : Mathf.Sin(u * Mathf.PI);
                float rOut = Mathf.Lerp(innerRadius, outerRadius, Mathf.Clamp01(0.25f + 0.75f * tipFactor));
                verts[i * 2] = new Vector3(sin * innerRadius, 0f, cos * innerRadius);
                verts[i * 2 + 1] = new Vector3(sin * rOut, 0f, cos * rOut);
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
            }

            int t = 0;
            for (int i = 0; i < segs; i++)
            {
                int i0 = i * 2;
                int i1 = i0 + 1;
                int i2 = i0 + 2;
                int i3 = i0 + 3;
                // Top face
                tris[t++] = i0; tris[t++] = i1; tris[t++] = i2;
                tris[t++] = i2; tris[t++] = i1; tris[t++] = i3;
                // Bottom face (double-sided)
                tris[t++] = i0; tris[t++] = i2; tris[t++] = i1;
                tris[t++] = i2; tris[t++] = i3; tris[t++] = i1;
            }

            var mesh = new Mesh { name = "ProceduralArc" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            return mesh;
        }

        public sealed class CharacterMotionAnim : MonoBehaviour
        {
            private float _phase;
            private float _walkCycle;
            private Vector3 _lastWorldPos;
            private bool _hasLastPos;
            private float _attackTimer;
            private float _attackDuration = 0.16f;
            private float _attackPower = 1f;
            private int _swingSign = 1;

            private void Awake()
            {
                _phase = Random.Range(0f, Mathf.PI * 2f);
            }

            public void TriggerAttackAnim(bool heavy = false)
            {
                _attackDuration = heavy ? 0.22f : 0.15f;
                _attackTimer = _attackDuration;
                _attackPower = heavy ? 1.45f : 1.0f;
                _swingSign = -_swingSign;
            }

            private void Update()
            {
                Transform root = transform.parent != null ? transform.parent : transform;
                Vector3 curPos = root.position;
                float speed = 0f;
                if (_hasLastPos && Time.deltaTime > 0.0001f)
                {
                    Vector3 delta = curPos - _lastWorldPos;
                    delta.y = 0f;
                    speed = delta.magnitude / Time.deltaTime;
                }
                _lastWorldPos = curPos;
                _hasLastPos = true;

                float moveFactor = Mathf.Clamp01(speed / 5.5f);
                if (moveFactor > 0.05f)
                {
                    _walkCycle += Time.deltaTime * (9.5f + moveFactor * 4.5f);
                }

                float bobY = Mathf.Abs(Mathf.Sin(_walkCycle)) * 0.09f * moveFactor;
                float strideRoll = Mathf.Sin(_walkCycle) * 5.5f * moveFactor;
                float forwardLean = 7.5f * moveFactor;

                float lungeZ = 0f;
                float atkPitch = 0f;
                float atkYaw = 0f;
                if (_attackTimer > 0f)
                {
                    _attackTimer = Mathf.Max(0f, _attackTimer - Time.deltaTime);
                    float p = Mathf.Sin((_attackTimer / Mathf.Max(0.01f, _attackDuration)) * Mathf.PI);
                    lungeZ = 0.22f * _attackPower * p;
                    atkPitch = 14f * _attackPower * p;
                    atkYaw = 22f * _swingSign * _attackPower * p;
                }

                float breathe = 1f + Mathf.Sin(Time.unscaledTime * 3.2f + _phase) * 0.025f;
                transform.localPosition = new Vector3(0f, bobY, lungeZ);
                transform.localRotation = Quaternion.Euler(forwardLean + atkPitch, atkYaw, strideRoll);
                transform.localScale = new Vector3(1f, breathe, 1f);
            }
        }

        private sealed class TelegraphAnim : MonoBehaviour
        {
            private Transform _fill;
            private float _duration;
            private float _elapsed;
            private bool _isRect;
            private float _targetDiameter;
            private Vector2 _targetSize;

            public void InitDisc(Transform fill, float targetDiameter, float duration)
            {
                _fill = fill;
                _targetDiameter = targetDiameter;
                _duration = Mathf.Max(0.05f, duration);
                _isRect = false;
            }

            public void InitRect(Transform fill, Vector2 targetSize, float duration)
            {
                _fill = fill;
                _targetSize = targetSize;
                _duration = Mathf.Max(0.05f, duration);
                _isRect = true;
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                if (_fill != null)
                {
                    if (_isRect)
                    {
                        _fill.localScale = new Vector3(_targetSize.x, Mathf.Lerp(0.02f, _targetSize.y, t), 1f);
                    }
                    else
                    {
                        float d = Mathf.Lerp(0.05f, _targetDiameter, t);
                        _fill.localScale = new Vector3(d, 0.01f, d);
                    }
                }
                if (_elapsed >= _duration)
                {
                    Destroy(gameObject);
                }
            }
        }

        private sealed class FloatingTextPopup : MonoBehaviour
        {
            private Text _text;
            private Color _startColor;
            private float _elapsed;
            private const float Lifetime = 0.65f;

            public void Init(Text text)
            {
                _text = text;
                _startColor = text.color;
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / Lifetime);
                transform.position += Vector3.up * (1.6f * Time.deltaTime);
                if (Camera.main != null)
                {
                    transform.rotation = Camera.main.transform.rotation;
                }
                if (_text != null)
                {
                    var c = _startColor;
                    c.a = 1f - t;
                    _text.color = c;
                }
                if (_elapsed >= Lifetime)
                {
                    Destroy(gameObject);
                }
            }
        }

        private sealed class HitBurstAnim : MonoBehaviour
        {
            private Material _mat;
            private Color _startColor;
            private float _maxRadius;
            private float _duration;
            private float _elapsed;

            public void Init(Material mat, float maxRadius, float duration)
            {
                _mat = mat;
                _startColor = mat.color;
                _maxRadius = maxRadius;
                _duration = Mathf.Max(0.05f, duration);
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                float scale = Mathf.Lerp(_maxRadius * 0.4f, _maxRadius * 2f, t);
                transform.localScale = Vector3.one * scale;
                if (_mat != null)
                {
                    var c = _startColor;
                    c.a = Mathf.Lerp(_startColor.a, 0f, t);
                    _mat.color = c;
                    if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);
                }
                if (_elapsed >= _duration)
                {
                    if (_mat != null) Destroy(_mat);
                    Destroy(gameObject);
                }
            }
        }

        private sealed class SlashArcAnim : MonoBehaviour
        {
            private Material _mat;
            private Mesh _mesh;
            private Color _startColor;
            private Quaternion _baseRot;
            private float _sweepDir;
            private float _duration;
            private float _elapsed;

            public void Init(Material mat, Mesh mesh, Quaternion baseRot, float sweepDir, float duration)
            {
                _mat = mat;
                _mesh = mesh;
                _startColor = mat.color;
                _baseRot = baseRot;
                _sweepDir = sweepDir;
                _duration = Mathf.Max(0.05f, duration);
                transform.rotation = _baseRot * Quaternion.Euler(0f, -38f * _sweepDir, 0f);
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                float ease = 1f - (1f - t) * (1f - t);
                float yaw = Mathf.Lerp(-38f * _sweepDir, 38f * _sweepDir, ease);
                transform.rotation = _baseRot * Quaternion.Euler(0f, yaw, 0f);
                float s = Mathf.Lerp(0.85f, 1.15f, ease);
                transform.localScale = new Vector3(s, 1f, s);
                if (_mat != null)
                {
                    var c = _startColor;
                    c.a = Mathf.Lerp(_startColor.a, 0f, t * t);
                    _mat.color = c;
                    if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);
                }
                if (_elapsed >= _duration) Destroy(gameObject);
            }

            private void OnDestroy()
            {
                if (_mat != null) Destroy(_mat);
                if (_mesh != null) Destroy(_mesh);
            }
        }

        private sealed class ShockwaveRingAnim : MonoBehaviour
        {
            private Material _mat;
            private Mesh _mesh;
            private Color _startColor;
            private float _maxRadius;
            private float _duration;
            private float _elapsed;

            public void Init(Material mat, Mesh mesh, float maxRadius, float duration)
            {
                _mat = mat;
                _mesh = mesh;
                _startColor = mat.color;
                _maxRadius = maxRadius;
                _duration = Mathf.Max(0.05f, duration);
                transform.localScale = new Vector3(_maxRadius * 0.2f, 1f, _maxRadius * 0.2f);
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                float ease = 1f - (1f - t) * (1f - t);
                float r = Mathf.Lerp(_maxRadius * 0.2f, _maxRadius, ease);
                transform.localScale = new Vector3(r, 1f, r);
                if (_mat != null)
                {
                    var c = _startColor;
                    c.a = Mathf.Lerp(_startColor.a, 0f, t);
                    _mat.color = c;
                    if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);
                }
                if (_elapsed >= _duration) Destroy(gameObject);
            }

            private void OnDestroy()
            {
                if (_mat != null) Destroy(_mat);
                if (_mesh != null) Destroy(_mesh);
            }
        }

        private sealed class WhirlwindVfxAnim : MonoBehaviour
        {
            private Transform _follow;
            private float _duration;
            private float _elapsed;
            private List<Material> _mats;
            private List<Mesh> _meshes;
            private List<Color> _startColors;

            public void Init(Transform follow, float duration, List<Material> mats, List<Mesh> meshes)
            {
                _follow = follow;
                _duration = Mathf.Max(0.1f, duration);
                _mats = mats;
                _meshes = meshes;
                _startColors = new List<Color>(mats.Count);
                for (int i = 0; i < mats.Count; i++) _startColors.Add(mats[i].color);
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                if (_follow != null) transform.position = _follow.position + Vector3.up * 0.9f;
                transform.Rotate(0f, 920f * Time.deltaTime, 0f, Space.World);
                float t = Mathf.Clamp01(_elapsed / _duration);
                float fade = t > 0.7f ? 1f - ((t - 0.7f) / 0.3f) : 1f;
                for (int i = 0; i < _mats.Count; i++)
                {
                    if (_mats[i] == null) continue;
                    var c = _startColors[i];
                    c.a = _startColors[i].a * fade;
                    _mats[i].color = c;
                    if (_mats[i].HasProperty("_BaseColor")) _mats[i].SetColor("_BaseColor", c);
                }
                if (_elapsed >= _duration) Destroy(gameObject);
            }

            private void OnDestroy()
            {
                if (_mats != null) for (int i = 0; i < _mats.Count; i++) if (_mats[i] != null) Destroy(_mats[i]);
                if (_meshes != null) for (int i = 0; i < _meshes.Count; i++) if (_meshes[i] != null) Destroy(_meshes[i]);
            }
        }

        private sealed class PillarFlashAnim : MonoBehaviour
        {
            private Material _mat;
            private Color _startColor;
            private float _baseWidth;
            private float _duration;
            private float _elapsed;

            public void Init(Material mat, float baseWidth, float duration)
            {
                _mat = mat;
                _startColor = mat.color;
                _baseWidth = baseWidth;
                _duration = Mathf.Max(0.05f, duration);
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                float w = Mathf.Lerp(_baseWidth * 1.1f, _baseWidth * 0.1f, t);
                float h = Mathf.Lerp(2.4f, 4.4f, t);
                transform.localScale = new Vector3(w, h, w);
                if (_mat != null)
                {
                    var c = _startColor;
                    c.a = Mathf.Lerp(_startColor.a, 0f, t);
                    _mat.color = c;
                    if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);
                }
                if (_elapsed >= _duration) Destroy(gameObject);
            }

            private void OnDestroy()
            {
                if (_mat != null) Destroy(_mat);
            }
        }

        private sealed class ShardFlyAnim : MonoBehaviour
        {
            private Material _mat;
            private Color _startColor;
            private Vector3 _dir;
            private float _speed;
            private float _duration;
            private float _elapsed;

            public void Init(Material mat, Vector3 dir, float speed, float duration)
            {
                _mat = mat;
                _startColor = mat.color;
                _dir = dir;
                _speed = speed;
                _duration = Mathf.Max(0.05f, duration);
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                transform.position += _dir * (_speed * (1f - t * 0.6f) * Time.deltaTime);
                float s = Mathf.Lerp(1f, 0.1f, t);
                transform.localScale = new Vector3(0.16f * s, 0.16f * s, 0.75f * s);
                if (_mat != null)
                {
                    var c = _startColor;
                    c.a = Mathf.Lerp(_startColor.a, 0f, t);
                    _mat.color = c;
                    if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);
                }
                if (_elapsed >= _duration) Destroy(gameObject);
            }

            private void OnDestroy()
            {
                if (_mat != null) Destroy(_mat);
            }
        }

        private sealed class ParticleQuadAnim : MonoBehaviour
        {
            private Material _mat;
            private Color _startColor;
            private float _maxSize;
            private float _duration;
            private float _elapsed;
            private float _spin;

            public void Init(Material mat, float maxSize, float duration)
            {
                _mat = mat;
                _startColor = mat != null ? mat.color : Color.white;
                _maxSize = Mathf.Max(0.4f, maxSize);
                _duration = Mathf.Max(0.05f, duration);
                _spin = Random.Range(-180f, 180f);
                transform.localScale = Vector3.one * (_maxSize * 0.3f);
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                float eased = 1f - (1f - t) * (1f - t);
                transform.localScale = Vector3.one * Mathf.Lerp(_maxSize * 0.3f, _maxSize, eased);
                var cam = Camera.main;
                if (cam != null)
                {
                    transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, _spin * t);
                }
                if (_mat != null)
                {
                    var c = _startColor;
                    c.a = Mathf.Lerp(_startColor.a, 0f, t);
                    _mat.color = c;
                    if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);
                }
                if (_elapsed >= _duration) Destroy(gameObject);
            }

            private void OnDestroy()
            {
                if (_mat != null) Destroy(_mat);
            }
        }

        private sealed class TexturedQuadFxAnim : MonoBehaviour
        {
            private Material _mat;
            private Color _startColor;
            private Quaternion _baseRot;
            private float _startScale;
            private float _endScale;
            private float _duration;
            private float _elapsed;
            private bool _billboard;
            private float _spinDegPerSec;

            public void Init(Material mat, Quaternion baseRot, float startScale, float endScale, float duration, bool billboard, float spinDegPerSec)
            {
                _mat = mat;
                _startColor = mat != null ? mat.color : Color.white;
                _baseRot = baseRot;
                _startScale = startScale;
                _endScale = endScale;
                _duration = Mathf.Max(0.05f, duration);
                _billboard = billboard;
                _spinDegPerSec = spinDegPerSec;
                transform.localScale = Vector3.one * _startScale;
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                float eased = 1f - (1f - t) * (1f - t);
                transform.localScale = Vector3.one * Mathf.Lerp(_startScale, _endScale, eased);
                Quaternion spin = Quaternion.Euler(0f, 0f, _spinDegPerSec * _elapsed);
                if (_billboard && Camera.main != null)
                {
                    transform.rotation = Camera.main.transform.rotation * spin;
                }
                else
                {
                    transform.rotation = _baseRot * spin;
                }
                if (_mat != null)
                {
                    var c = _startColor;
                    c.a = Mathf.Lerp(_startColor.a, 0f, t * t);
                    _mat.color = c;
                    if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);
                }
                if (_elapsed >= _duration) Destroy(gameObject);
            }

            private void OnDestroy()
            {
                if (_mat != null) Destroy(_mat);
            }
        }

        private sealed class SpinBillboardFx : MonoBehaviour
        {
            private Material _mat;
            private float _scale;
            private float _spinSpeed;
            private float _angle;

            public void Init(Material mat, float scale, float spinSpeed)
            {
                _mat = mat;
                _scale = scale;
                _spinSpeed = spinSpeed;
                transform.localScale = Vector3.one * _scale;
            }

            private void Update()
            {
                _angle += _spinSpeed * Time.deltaTime;
                float pulse = 1f + Mathf.Sin(Time.time * 16f) * 0.1f;
                transform.localScale = Vector3.one * (_scale * pulse);
                if (Camera.main != null)
                {
                    transform.rotation = Camera.main.transform.rotation * Quaternion.Euler(0f, 0f, _angle);
                }
            }

            private void OnDestroy()
            {
                if (_mat != null) Destroy(_mat);
            }
        }
    }
}
