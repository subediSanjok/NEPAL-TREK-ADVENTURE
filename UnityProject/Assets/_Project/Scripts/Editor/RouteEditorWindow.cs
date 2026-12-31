#if UNITY_EDITOR
using NepalTrek.World.Routes;
using UnityEditor;
using UnityEngine;

namespace NepalTrek.EditorTools
{
    /// <summary>
    /// Scene View interactive spline handle editor for TerrainRouteSpline.
    /// Allows designers to drag control points directly in the Unity Scene View.
    /// </summary>
    [CustomEditor(typeof(TerrainRouteSpline))]
    public class TerrainRouteSplineInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var spline = (TerrainRouteSpline)target;

            EditorGUILayout.Space();
            if (GUILayout.Button("Apply Category Width & Prop Defaults"))
            {
                Undo.RecordObject(spline, "Apply Route Defaults");
                spline.ApplyCategoryDefaults();
            }
            if (GUILayout.Button("Snap All Points to Terrain"))
            {
                Undo.RecordObject(spline, "Snap Route to Terrain");
                spline.SnapControlPointsToTerrain();
            }
            if (GUILayout.Button("Rebuild Terrain-Conformed Mesh & Props"))
            {
                spline.RebuildMeshAndProps();
            }
        }

        private void OnSceneGUI()
        {
            var spline = (TerrainRouteSpline)target;
            if (spline.controlPoints == null) return;

            for (int i = 0; i < spline.controlPoints.Count; i++)
            {
                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.PositionHandle(spline.controlPoints[i], Quaternion.identity);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(spline, "Move Route Control Point");
                    moved.y = TerrainRouteSpline.SampleAnyTerrainHeight(moved);
                    spline.controlPoints[i] = moved;
                    spline.RebuildMeshAndProps();
                }
            }
        }
    }

    /// <summary>
    /// Editor toolbox for creating roads, trekking trails, rivers, waterfalls, lakes,
    /// and a connected first-region route network.
    /// </summary>
    public class RouteEditorWindow : EditorWindow
    {
        private RouteCategory _selectedCategory = RouteCategory.DirtMountainRoad;

        [MenuItem("Nepal Trek Adventure/World Tools/Route & Natural Feature Editor")]
        public static void OpenWindow()
        {
            GetWindow<RouteEditorWindow>("Nepal Route Editor");
        }

        private void OnGUI()
        {
            GUILayout.Label("Roads, Trekking Trails & Natural Features", EditorStyles.boldLabel);
            _selectedCategory = (RouteCategory)EditorGUILayout.EnumPopup("Route Category", _selectedCategory);

            if (GUILayout.Button("Create New Editable Route Spline", GUILayout.Height(28)))
            {
                CreateRoute(_selectedCategory, _selectedCategory.ToString(), new Vector3(250f, 0f, 150f), new Vector3(360f, 0f, 340f), 2, 24f);
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Build Connected First-Region Road, Trail & River Network", GUILayout.Height(34)))
            {
                BuildFirstRegionNetwork();
            }
        }

        public static void BuildFirstRegionNetwork()
        {
            var root = GameObject.Find("FirstRegion_RouteNetwork") ?? new GameObject("FirstRegion_RouteNetwork");
            Undo.RegisterCreatedObjectUndo(root, "Build First Region Route Network");

            // 1. Paved mountain road with switchbacks from Lakeside Settlement -> Mountain Village
            CreateRoute(RouteCategory.PavedMountainRoad, "Pokhara_To_Village_Road",
                new Vector3(285f, 0f, 175f), new Vector3(520f, 0f, 460f), 3, 28f, root.transform);

            // 2. Dirt off-road motorcycle spur to Mountain Pass
            CreateRoute(RouteCategory.DirtMountainRoad, "MountainPass_DirtRoad",
                new Vector3(520f, 0f, 460f), new Vector3(680f, 0f, 540f), 2, 18f, root.transform);

            // 3. Forest trekking trail from Mountain Village -> Alpine Campsite & Viewpoint
            CreateRoute(RouteCategory.ForestTrail, "Village_To_Campsite_Trail",
                new Vector3(520f, 0f, 460f), new Vector3(690f, 0f, 740f), 2, 22f, root.transform);

            // 4. Valley contour river
            CreateRoute(RouteCategory.RiverContour, "Seti_Valley_River",
                new Vector3(240f, 0f, 40f), new Vector3(310f, 0f, 920f), 3, 45f, root.transform);

            Debug.Log("[RouteEditorWindow] Created connected first-region road, trekking trail, and valley river network.");
        }

        private static TerrainRouteSpline CreateRoute(RouteCategory cat, string name, Vector3 start, Vector3 end, int hairpins, float amp, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var spline = go.AddComponent<TerrainRouteSpline>();
            spline.category = cat;
            spline.routeName = name;
            spline.ApplyCategoryDefaults();
            spline.GenerateSwitchbacks(start, end, hairpins, amp);
            spline.RebuildMeshAndProps();
            Selection.activeGameObject = go;
            return spline;
        }
    }
}
#endif
