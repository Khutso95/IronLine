using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace IronLine
{
    /// <summary>
    /// Builds the radio-outpost raid the first time Play mode starts.
    /// </summary>
    public static class RaidLevel
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (GameObject.Find("Player") != null)
                return;

            Camera leftover = Camera.main;
            Transform root = new GameObject("Outpost").transform;
            SetAtmosphere();
            TuneSun();

            Material grass = Lit(new Color(0.24f, 0.34f, 0.16f), 0.04f, 0f);
            Material yard = Lit(new Color(0.4f, 0.36f, 0.28f), 0.08f, 0f);
            Material road = Lit(new Color(0.22f, 0.22f, 0.21f), 0.12f, 0f);
            Material concrete = Lit(new Color(0.55f, 0.52f, 0.48f), 0.16f, 0f);
            Material bag = Lit(new Color(0.24f, 0.22f, 0.16f), 0.05f, 0f);
            Material wood = Lit(new Color(0.36f, 0.24f, 0.13f), 0.12f, 0f);
            Material metal = Lit(new Color(0.14f, 0.14f, 0.15f), 0.55f, 0.7f);
            Material truckPaint = Lit(new Color(0.30f, 0.33f, 0.26f), 0.35f, 0.2f);
            Material glass = Glow(new Color(0.25f, 0.55f, 0.85f), 1.6f);
            Material leafA = Lit(new Color(0.14f, 0.32f, 0.15f), 0.02f, 0f);
            Material leafB = Lit(new Color(0.20f, 0.36f, 0.16f), 0.02f, 0f);
            Material trunk = Lit(new Color(0.28f, 0.17f, 0.08f), 0.05f, 0f);
            Material uniform = Lit(new Color(0.30f, 0.34f, 0.22f), 0.08f, 0f);
            Material marksman = Lit(new Color(0.16f, 0.18f, 0.15f), 0.1f, 0f);
            Material skin = Lit(new Color(0.58f, 0.42f, 0.31f), 0.15f, 0f);
            Material rifle = Lit(new Color(0.08f, 0.08f, 0.09f), 0.45f, 0.55f);
            Material tan = Lit(new Color(0.45f, 0.38f, 0.24f), 0.2f, 0.15f);
            Material ammo = Lit(new Color(0.22f, 0.46f, 0.2f), 0.4f, 0.35f);
            Material band = Lit(new Color(0.62f, 0.1f, 0.08f), 0.2f, 0f);
            Material glow = Glow(new Color(1f, 0.28f, 0.12f), 2.4f);

            Shape(root, "Ground", PrimitiveType.Cube, new Vector3(0f, -0.5f, 0f), new Vector3(170f, 1f, 170f), grass, true, Quaternion.identity);
            Shape(root, "Yard", PrimitiveType.Plane, new Vector3(0f, 0.02f, 2f), new Vector3(3.55f, 1f, 2.75f), yard, false, Quaternion.identity);
            Shape(root, "Road", PrimitiveType.Plane, new Vector3(0f, 0.025f, -22f), new Vector3(0.7f, 1f, 2.5f), road, false, Quaternion.identity);

            BuildWalls(root, concrete);
            BuildShelter(root, concrete);
            BuildStructures(root, concrete, glass, wood, metal, glow);
            BuildCover(root, bag, wood, metal, truckPaint, ammo);
            BuildTrees(root, trunk, leafA, leafB);

            var missionObject = new GameObject("Mission");
            missionObject.transform.SetParent(root, false);
            MissionState mission = missionObject.AddComponent<MissionState>();

            Transform player = BuildPlayer(root, mission, metal, tan, skin);
            mission.Player = player.GetComponent<Health>();
            mission.RadioPoint = new Vector3(-2f, 1.2f, 11.2f);
            mission.Mark(new Vector3(0f, 3f, -12f));
            mission.Say("Night drop. Clear the garrison, then uplink the radio.", 7f);
            var uplink = new GameObject("RadioUplink");
            uplink.transform.SetParent(root, false);
            uplink.transform.position = mission.RadioPoint;
            uplink.AddComponent<RadioUplink>();

            BuildGarrison(root, player, mission, uniform, marksman, skin, rifle, metal, band);
            BuildNightLife(root);

            if (leftover != null)
            {
                leftover.enabled = false;
                AudioListener listener = leftover.GetComponent<AudioListener>();
                if (listener != null)
                    listener.enabled = false;
                Object.Destroy(leftover.gameObject);
            }

            BuildGrade(root);
        }

        static void BuildWalls(Transform root, Material concrete)
        {
            Wall(root, concrete, new Vector3(-10.75f, 1.7f, -12f), new Vector3(14.5f, 3.4f, 0.45f));
            Wall(root, concrete, new Vector3(10.75f, 1.7f, -12f), new Vector3(14.5f, 3.4f, 0.45f));
            Wall(root, concrete, new Vector3(-18f, 1.7f, 2f), new Vector3(0.45f, 3.4f, 28f));
            Wall(root, concrete, new Vector3(18f, 1.7f, 2f), new Vector3(0.45f, 3.4f, 28f));
            Wall(root, concrete, new Vector3(0f, 1.7f, 16f), new Vector3(36.5f, 3.4f, 0.45f));
            Wall(root, concrete, new Vector3(2f, 1.05f, 0.2f), new Vector3(8f, 2.1f, 0.4f));
        }

        static void Wall(Transform root, Material material, Vector3 position, Vector3 scale)
        {
            Shape(root, "Wall", PrimitiveType.Cube, position, scale, material, true, Quaternion.identity);
        }

        static void BuildShelter(Transform root, Material concrete)
        {
            var shelter = new GameObject("Shelter");
            shelter.transform.SetParent(root, false);
            shelter.transform.position = new Vector3(-6.5f, 0f, 2.5f);
            Shape(shelter.transform, "Roof", PrimitiveType.Cube, new Vector3(0f, 2.55f, 0f), new Vector3(3.4f, 0.18f, 3.2f), concrete, true, Quaternion.identity);
            Shape(shelter.transform, "Post", PrimitiveType.Cube, new Vector3(-1.45f, 1.2f, -1.35f), new Vector3(0.22f, 2.4f, 0.22f), concrete, true, Quaternion.identity);
            Shape(shelter.transform, "Post", PrimitiveType.Cube, new Vector3(1.45f, 1.2f, -1.35f), new Vector3(0.22f, 2.4f, 0.22f), concrete, true, Quaternion.identity);
            Shape(shelter.transform, "Post", PrimitiveType.Cube, new Vector3(-1.45f, 1.2f, 1.35f), new Vector3(0.22f, 2.4f, 0.22f), concrete, true, Quaternion.identity);
            Shape(shelter.transform, "Post", PrimitiveType.Cube, new Vector3(1.45f, 1.2f, 1.35f), new Vector3(0.22f, 2.4f, 0.22f), concrete, true, Quaternion.identity);
        }

        static void BuildStructures(Transform root, Material concrete, Material glass, Material wood, Material metal, Material glow)
        {
            Shape(root, "Barracks", PrimitiveType.Cube, new Vector3(-11f, 1.6f, 6f), new Vector3(7.2f, 3.2f, 5f), concrete, true, Quaternion.identity);
            Shape(root, "BarracksWindows", PrimitiveType.Cube, new Vector3(-11f, 1.9f, 3.55f), new Vector3(4.6f, 0.7f, 0.08f), glass, false, Quaternion.identity);

            Shape(root, "ShackWall", PrimitiveType.Cube, new Vector3(-5f, 1.45f, 11.2f), new Vector3(0.28f, 2.9f, 5f), concrete, true, Quaternion.identity);
            Shape(root, "ShackWall", PrimitiveType.Cube, new Vector3(1f, 1.45f, 11.2f), new Vector3(0.28f, 2.9f, 5f), concrete, true, Quaternion.identity);
            Shape(root, "ShackWall", PrimitiveType.Cube, new Vector3(-2f, 1.45f, 13.65f), new Vector3(6.2f, 2.9f, 0.28f), concrete, true, Quaternion.identity);
            Shape(root, "ShackRoof", PrimitiveType.Cube, new Vector3(-2f, 2.95f, 11.2f), new Vector3(6.4f, 0.18f, 5.2f), concrete, true, Quaternion.identity);
            Shape(root, "Crate", PrimitiveType.Cube, new Vector3(-3.2f, 0.45f, 10.2f), new Vector3(0.9f, 0.9f, 0.9f), wood, true, Quaternion.identity);

            Shape(root, "Antenna", PrimitiveType.Cylinder, new Vector3(-2f, 4.3f, 12.4f), new Vector3(0.08f, 1.4f, 0.08f), metal, false, Quaternion.identity);
            var lampObject = new GameObject("AntennaLight");
            lampObject.transform.SetParent(root, false);
            lampObject.transform.position = new Vector3(-2f, 5.85f, 12.4f);
            Light lamp = lampObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 8f;
            lamp.intensity = 2.2f;
            lamp.shadows = LightShadows.None;
            Shape(lampObject.transform, "Bulb", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.22f, glow, false, Quaternion.identity);
            lampObject.AddComponent<AntennaLamp>();

            BuildTower(root, concrete, metal);
        }

        static void BuildTower(Transform root, Material concrete, Material metal)
        {
            Vector3 basePoint = new Vector3(13f, 0f, 12f);
            Shape(root, "Deck", PrimitiveType.Cube, basePoint + new Vector3(0f, 4.1f, 0f), new Vector3(4.2f, 0.28f, 4.2f), concrete, true, Quaternion.identity);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Shape(root, "Leg", PrimitiveType.Cube, basePoint + new Vector3(x * 1.7f, 2f, z * 1.7f), new Vector3(0.28f, 4f, 0.28f), concrete, true, Quaternion.identity);
                }
            }

            Shape(root, "Rail", PrimitiveType.Cube, basePoint + new Vector3(0f, 4.85f, -1.85f), new Vector3(4f, 0.9f, 0.12f), concrete, true, Quaternion.identity);
            Shape(root, "Rail", PrimitiveType.Cube, basePoint + new Vector3(-1.85f, 4.85f, 0f), new Vector3(0.12f, 0.9f, 3.6f), concrete, true, Quaternion.identity);
            Shape(root, "Rail", PrimitiveType.Cube, basePoint + new Vector3(1.85f, 4.85f, 0.4f), new Vector3(0.12f, 0.9f, 2.8f), concrete, true, Quaternion.identity);
            Shape(root, "Ladder", PrimitiveType.Cube, basePoint + new Vector3(0f, 2f, -2.15f), new Vector3(0.5f, 4f, 0.08f), metal, false, Quaternion.identity);
        }

        static void BuildCover(Transform root, Material bag, Material wood, Material metal, Material truckPaint, Material ammo)
        {
            Bags(root, bag, new Vector3(-1.35f, 0f, -20.6f), new Vector3(0.95f, 0f, 0f), 4);
            Bags(root, bag, new Vector3(-8.3f, 0f, -7.4f), new Vector3(0.9f, 0f, 0f), 2);
            Bags(root, bag, new Vector3(6.2f, 0f, 3.6f), new Vector3(0.9f, 0f, 0f), 3);

            Shape(root, "Crate", PrimitiveType.Cube, new Vector3(4.5f, 0.55f, -2.5f), new Vector3(1.1f, 1.1f, 1.1f), wood, true, Quaternion.identity);
            Shape(root, "Crate", PrimitiveType.Cube, new Vector3(5.7f, 0.55f, -2.55f), new Vector3(1.1f, 1.1f, 1.1f), wood, true, Quaternion.identity);
            Shape(root, "Crate", PrimitiveType.Cube, new Vector3(5.1f, 1.6f, -2.5f), new Vector3(1f, 0.95f, 1f), wood, true, Quaternion.identity);
            Material fuel = Glow(new Color(0.55f, 0.08f, 0.04f), 0.35f);
            Fuel(root, new Vector3(-4.4f, 0.55f, 8.2f), fuel);
            Fuel(root, new Vector3(-3.6f, 0.55f, 8.7f), fuel);
            Fuel(root, new Vector3(5.3f, 0.55f, -4.2f), fuel);
            Fuel(root, new Vector3(8.6f, 0.55f, 2.3f), fuel);
            Shape(root, "Rock", PrimitiveType.Sphere, new Vector3(6f, 0.4f, -16.2f), new Vector3(1.5f, 0.9f, 1.25f), Lit(new Color(0.34f, 0.33f, 0.3f), 0.08f, 0f), true, Quaternion.identity);
            Shape(root, "Rock", PrimitiveType.Sphere, new Vector3(-6.4f, 0.35f, -15.5f), new Vector3(1.15f, 0.75f, 1.3f), Lit(new Color(0.32f, 0.31f, 0.28f), 0.08f, 0f), true, Quaternion.identity);

            ModelKit.PlaceWorld("sedan", "car-colors", 1.45f, new Vector3(-8.2f, 0f, -17.5f), Quaternion.Euler(0f, 110f, 0f), root, true);
            ModelKit.PlaceWorld("suv", "car-colors", 1.7f, new Vector3(7.5f, 0f, -16.4f), Quaternion.Euler(0f, -20f, 0f), root, true);
            ModelKit.PlaceWorld("van", "car-colors", 2.05f, new Vector3(-24f, 0f, 8f), Quaternion.Euler(0f, 90f, 0f), root, true);
            ModelKit.PlaceWorld("house-a", "building-colors", 6.5f, new Vector3(-11f, 0f, 6.2f), Quaternion.Euler(0f, 180f, 0f), root, true);
            ModelKit.PlaceWorld("house-b", "building-colors", 8f, new Vector3(26f, 0f, 4f), Quaternion.identity, root, false);
            ModelKit.PlaceWorld("tower", "building-colors", 14f, new Vector3(-32f, 0f, 18f), Quaternion.identity, root, false);
            GameObject barracks = GameObject.Find("Barracks");
            if (barracks != null)
                barracks.SetActive(false);

            GameObject crate = Shape(root, "AmmoCrate", PrimitiveType.Cube, new Vector3(3.1f, 0.4f, -21.4f), new Vector3(0.7f, 0.55f, 0.7f), ammo, true, Quaternion.identity);
            var zone = new GameObject("AmmoPickup");
            zone.transform.SetParent(crate.transform, false);
            BoxCollider trigger = zone.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.8f, 2.2f, 1.8f);
            Rigidbody body = zone.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            zone.AddComponent<AmmoCrate>();
            var lampObject = new GameObject("AmmoLight");
            lampObject.transform.SetParent(crate.transform, false);
            lampObject.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            Light lamp = lampObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 3.5f;
            lamp.color = new Color(0.45f, 1f, 0.4f);
            lamp.intensity = 1.4f;
            lamp.shadows = LightShadows.None;
        }

        static void Fuel(Transform parent, Vector3 position, Material material)
        {
            GameObject drum = Shape(parent, "FuelDrum", PrimitiveType.Cylinder, position, new Vector3(0.7f, 0.55f, 0.7f), material, true, Quaternion.identity);
            drum.AddComponent<FuelDrum>().Arm();
        }

        static void Bags(Transform root, Material material, Vector3 start, Vector3 step, int count)
        {
            for (int i = 0; i < count; i++)
                Shape(root, "Sandbag", PrimitiveType.Cube, start + step * i + Vector3.up * 0.58f, new Vector3(0.9f, 1.16f, 0.52f), material, true, Quaternion.identity);
        }

        static void BuildTrees(Transform root, Material trunk, Material leafA, Material leafB)
        {
            Vector3[] spots =
            {
                new Vector3(14f, 0f, -28f), new Vector3(-15f, 0f, -27f), new Vector3(24f, 0f, -18f),
                new Vector3(-24f, 0f, -14f), new Vector3(26f, 0f, 4f), new Vector3(-26f, 0f, 8f),
                new Vector3(22f, 0f, 24f), new Vector3(-18f, 0f, 26f), new Vector3(8f, 0f, 28f),
                new Vector3(-8f, 0f, -32f), new Vector3(30f, 0f, -6f), new Vector3(-30f, 0f, -2f)
            };
            var random = new System.Random(11);
            for (int i = 0; i < spots.Length; i++)
            {
                float scale = 0.85f + (float)random.NextDouble() * 0.55f;
                var tree = new GameObject("Tree");
                tree.transform.SetParent(root, false);
                tree.transform.position = spots[i];
                Shape(tree.transform, "Trunk", PrimitiveType.Cylinder, new Vector3(0f, 1.4f * scale, 0f), new Vector3(0.38f, 1.4f, 0.38f) * scale, trunk, true, Quaternion.identity);
                Shape(tree.transform, "Crown", PrimitiveType.Sphere, new Vector3(0f, 3.3f * scale, 0f), new Vector3(2.3f, 1.7f, 2.3f) * scale, i % 2 == 0 ? leafA : leafB, false, Quaternion.identity);
            }
        }

        static Transform BuildPlayer(Transform root, MissionState mission, Material metal, Material tan, Material skin)
        {
            var player = new GameObject("Player");
            player.transform.SetParent(root, false);
            player.transform.SetPositionAndRotation(new Vector3(0f, 0.08f, -23.4f), Quaternion.LookRotation(Vector3.forward));
            CharacterController body = player.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.32f;
            body.center = new Vector3(0f, 0.9f, 0f);
            body.stepOffset = 0.28f;
            body.slopeLimit = 48f;
            body.skinWidth = 0.04f;

            Health health = player.AddComponent<Health>();
            health.Team = Team.Player;
            HitscanWeapon weapon = player.AddComponent<HitscanWeapon>();
            FirstPersonController motor = player.AddComponent<FirstPersonController>();

            var viewObject = new GameObject("View");
            viewObject.transform.SetParent(player.transform, false);
            viewObject.transform.localPosition = new Vector3(0f, 1.64f, 0.05f);
            viewObject.tag = "MainCamera";
            Camera camera = viewObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 400f;
            camera.fieldOfView = 68f;
            viewObject.AddComponent<AudioListener>();
            UniversalAdditionalCameraData extra = viewObject.AddComponent<UniversalAdditionalCameraData>();
            extra.renderPostProcessing = true;

            Transform gun = BuildRifle(viewObject.transform, metal, tan, skin);
            var flashObject = new GameObject("MuzzleFlash");
            flashObject.transform.SetParent(gun, false);
            flashObject.transform.localPosition = new Vector3(0f, 0.02f, 0.62f);
            Light flash = flashObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 4.5f;
            flash.intensity = 0f;
            flash.color = new Color(1f, 0.86f, 0.62f);
            flash.shadows = LightShadows.None;

            weapon.Bind(motor, gun, flash);
            motor.Bind(camera, weapon, health);
            if (ModelKit.AttachPerson(player.transform, "player-skin", 1.75f))
                gun.gameObject.SetActive(false);
            MissionHud hud = viewObject.AddComponent<MissionHud>();
            hud.Bind(health, weapon, mission, motor);
            return player.transform;
        }

        static Transform BuildRifle(Transform camera, Material metal, Material tan, Material skin)
        {
            var gun = new GameObject("MK16");
            gun.transform.SetParent(camera, false);
            Shape(gun.transform, "Receiver", PrimitiveType.Cube, new Vector3(0f, 0f, 0.16f), new Vector3(0.07f, 0.08f, 0.28f), metal, false, Quaternion.identity);
            Shape(gun.transform, "Barrel", PrimitiveType.Cube, new Vector3(0f, 0.015f, 0.44f), new Vector3(0.02f, 0.02f, 0.34f), metal, false, Quaternion.identity);
            Shape(gun.transform, "Mag", PrimitiveType.Cube, new Vector3(0f, -0.075f, 0.1f), new Vector3(0.032f, 0.11f, 0.05f), tan, false, Quaternion.identity);
            Shape(gun.transform, "Stock", PrimitiveType.Cube, new Vector3(0f, 0.005f, -0.02f), new Vector3(0.045f, 0.07f, 0.16f), metal, false, Quaternion.identity);
            Shape(gun.transform, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.055f, 0.04f), new Vector3(0.03f, 0.08f, 0.04f), tan, false, Quaternion.identity);
            Shape(gun.transform, "Sight", PrimitiveType.Cube, new Vector3(0f, 0.055f, 0.14f), new Vector3(0.02f, 0.032f, 0.07f), metal, false, Quaternion.identity);
            Shape(gun.transform, "Hand", PrimitiveType.Cube, new Vector3(0.02f, -0.04f, 0.22f), new Vector3(0.045f, 0.045f, 0.08f), skin, false, Quaternion.identity);
            return gun.transform;
        }

        static void BuildGarrison(Transform root, Transform player, MissionState mission, Material uniform, Material marksmanCloth, Material skin, Material rifle, Material metal, Material band)
        {
            var garrison = new GameObject("Garrison");
            garrison.transform.SetParent(root, false);
            Transform parent = garrison.transform;
            Soldier(parent, new Vector3(-4.3f, 0.06f, -9.1f), new Vector3(0f, 0f, -14f), player, mission, uniform, skin, rifle, metal, band, false, false, Vector3.zero);
            Soldier(parent, new Vector3(5.2f, 0.06f, -1.15f), new Vector3(-6f, 0f, -1f), player, mission, uniform, skin, rifle, metal, band, false, false, Vector3.zero);
            Soldier(parent, new Vector3(7.6f, 0.06f, 5.1f), new Vector3(2f, 0f, 5f), player, mission, uniform, skin, rifle, metal, band, false, true, new Vector3(7.6f, 0.06f, 8.4f));
            Soldier(parent, new Vector3(-16.1f, 0.06f, -4.5f), new Vector3(-16.1f, 0f, 1f), player, mission, uniform, skin, rifle, metal, band, false, true, new Vector3(-16.1f, 0.06f, 1f));
            Soldier(parent, new Vector3(-2f, 0.06f, 11.3f), new Vector3(-2f, 0f, 6f), player, mission, uniform, skin, rifle, metal, band, false, false, Vector3.zero);
            Soldier(parent, new Vector3(13f, 4.32f, 12f), new Vector3(0f, 4f, -12f), player, mission, marksmanCloth, skin, rifle, metal, band, true, false, Vector3.zero);
        }

        static void Soldier(Transform parent, Vector3 position, Vector3 lookAt, Transform player, MissionState mission, Material uniform, Material skin, Material rifle, Material metal, Material band, bool sniper, bool walks, Vector3 patrolTo)
        {
            var soldier = new GameObject(sniper ? "Marksman" : "Soldier");
            soldier.transform.SetParent(parent, false);
            Vector3 flat = lookAt - position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.001f)
                flat = Vector3.forward;
            soldier.transform.SetPositionAndRotation(position, Quaternion.LookRotation(flat.normalized, Vector3.up));

            CharacterController body = soldier.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.32f;
            body.center = new Vector3(0f, 0.9f, 0f);
            body.stepOffset = 0.25f;
            body.slopeLimit = 50f;

            Health health = soldier.AddComponent<Health>();
            health.Team = Team.Hostile;
            health.Max = sniper ? 80f : 100f;
            health.Current = health.Max;
            health.Died += mission.RegisterKill;
            mission.Hostiles++;

            EnemySoldier ai = soldier.AddComponent<EnemySoldier>();
            ai.Configure(player, sniper, walks, patrolTo);

            if (ModelKit.AttachPerson(soldier.transform, "enemy-skin", 1.75f))
                return;

            Shape(soldier.transform, "Body", PrimitiveType.Capsule, new Vector3(0f, 0.9f, 0f), new Vector3(0.5f, 0.9f, 0.5f), uniform, false, Quaternion.identity);
            Shape(soldier.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.62f, 0.02f), Vector3.one * 0.28f, skin, false, Quaternion.identity);
            Shape(soldier.transform, "Helmet", PrimitiveType.Sphere, new Vector3(0f, 1.74f, 0f), new Vector3(0.34f, 0.2f, 0.34f), metal, false, Quaternion.identity);
            Shape(soldier.transform, "Vest", PrimitiveType.Cube, new Vector3(0f, 1.12f, 0.08f), new Vector3(0.42f, 0.42f, 0.18f), sniper ? metal : uniform, false, Quaternion.identity);
            Shape(soldier.transform, "Band", PrimitiveType.Cube, new Vector3(0.24f, 1.18f, 0f), Vector3.one * 0.07f, band, false, Quaternion.identity);
            Shape(soldier.transform, "Rifle", PrimitiveType.Cube, new Vector3(0.18f, 1.12f, 0.38f), new Vector3(0.05f, 0.05f, 0.62f), rifle, false, Quaternion.identity);
        }

        static void SetAtmosphere()
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader);
                sky.SetFloat("_SunSize", 0.04f);
                sky.SetFloat("_AtmosphereThickness", 0.9f);
                sky.SetFloat("_Exposure", 1.05f);
                sky.SetColor("_SkyTint", new Color(0.55f, 0.64f, 0.78f));
                sky.SetColor("_GroundColor", new Color(0.28f, 0.3f, 0.24f));
                RenderSettings.skybox = sky;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.72f, 0.76f, 0.8f);
            RenderSettings.fogStartDistance = 80f;
            RenderSettings.fogEndDistance = 220f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.4f, 0.4f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.16f, 0.13f);
            QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly;
            QualitySettings.shadowDistance = 40f;
        }

        static void TuneSun()
        {
            Light sun = null;
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (light.type == LightType.Directional)
                {
                    sun = light;
                    break;
                }
            }

            if (sun == null)
            {
                var lightObject = new GameObject("Sun");
                sun = lightObject.AddComponent<Light>();
                sun.type = LightType.Directional;
            }

            sun.intensity = 1.05f;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 0.7f;
            sun.transform.rotation = Quaternion.Euler(42f, -28f, 0f);
            RenderSettings.sun = sun;
        }

        static void BuildGrade(Transform root)
        {
            var volumeObject = new GameObject("Grade");
            volumeObject.transform.SetParent(root, false);
            Volume volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 20f;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;

            Tonemapping tone = profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            ColorAdjustments color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(0.42f);
            color.contrast.Override(22f);
            color.saturation.Override(-8f);
            color.colorFilter.Override(new Color(0.78f, 0.86f, 1f));
            Bloom bloom = profile.Add<Bloom>();
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(0.2f);
            Vignette vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.28f);
            vignette.smoothness.Override(0.45f);
        }

        static void BuildNightLife(Transform root)
        {
            Material warmBulb = Glow(new Color(1f, 0.72f, 0.35f), 1.2f);
            Lamp(root, new Vector3(0f, 3.2f, -11.7f), new Color(1f, 0.72f, 0.4f), 8f, 1.4f, warmBulb);

            var spotObject = new GameObject("Searchlight");
            spotObject.transform.SetParent(root, false);
            spotObject.transform.SetPositionAndRotation(new Vector3(13f, 6.15f, 11.2f), Quaternion.LookRotation(new Vector3(-0.45f, -0.28f, -1f)));
            Light spot = spotObject.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.94f, 0.8f);
            spot.intensity = 6f;
            spot.range = 36f;
            spot.spotAngle = 28f;
            spot.shadows = LightShadows.None;
            spotObject.AddComponent<Searchlight>();
        }

        static void Lamp(Transform root, Vector3 position, Color color, float range, float intensity, Material bulb)
        {
            Shape(root, "LampPole", PrimitiveType.Cube, new Vector3(position.x, 1.55f, position.z), new Vector3(0.14f, 3.1f, 0.14f), Lit(new Color(0.12f, 0.12f, 0.12f), 0.4f, 0.6f), true, Quaternion.identity);
            var head = new GameObject("Lamp");
            head.transform.SetParent(root, false);
            head.transform.position = new Vector3(position.x, 3.15f, position.z);
            Light light = head.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            Shape(head.transform, "Bulb", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.28f, bulb, false, Quaternion.identity);
        }

        static GameObject Shape(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 scale, Material material, bool solid, Quaternion localRotation)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            go.transform.localScale = scale;
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = material;
            if (!solid)
                Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        static Material Lit(Color color, float smoothness, float metallic)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");

            var material = new Material(shader);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", metallic);
            material.color = color;
            return material;
        }

        static Material Glow(Color color, float intensity)
        {
            Material material = Lit(color, 0.5f, 0f);
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * intensity);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            return material;
        }
    }

    public class AntennaLamp : MonoBehaviour
    {
        Light lamp;

        void Awake()
        {
            lamp = GetComponent<Light>();
        }

        void Update()
        {
            if (lamp == null)
                return;

            bool clear = MissionState.Instance != null && MissionState.Instance.Complete;
            lamp.color = clear ? new Color(0.35f, 1f, 0.45f) : new Color(1f, 0.22f, 0.12f);
            lamp.enabled = clear || Mathf.PingPong(Time.time, 0.5f) > 0.2f;
        }
    }
}
