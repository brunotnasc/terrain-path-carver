using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;

//[RequireComponent(typeof(Camera), typeof(WorldSpacePositionSampler))]
public class BezierPath2D : MonoBehaviour
{
    public class Polyline2D
    {
        private GameObject parent;
        private GameObject vObjectPrefab;
        private Material vMaterial;
        private Material lineMaterial;
        private Mesh lineMesh;
        private Color color;

        public List<Vector2> vertices = new List<Vector2>();
        public List<GameObject> vObjects = new List<GameObject>();

        public Polyline2D(GameObject prefab, Color color)
        {
            parent = new GameObject("Polyline");
            vObjectPrefab = prefab;
            vMaterial = new Material(vObjectPrefab.GetComponent<MeshRenderer>().sharedMaterial);
            vMaterial.color = color;
            this.color = color;
            CreateLineMaterial(out lineMaterial, color, false);
        }

        public void Add(float x, float y)
        {
            vertices.Add(new Vector2(x, y));
            GameObject vertex = Instantiate(vObjectPrefab, new Vector3(x, y, 0f), Quaternion.identity, parent.transform);
            vertex.name = "Vertex_" + vertices.Count.ToString();
            vertex.GetComponent<MeshRenderer>().material = vMaterial;
            vObjects.Add(vertex);
        }

        public void UpdateMesh()
        {
            Vector3[] vert = new Vector3[vertices.Count];
            int[] ind = new int[(vertices.Count - 1) * 2];

            for (int i = 0; i < vertices.Count; i++)
            {
                vert[i] = vertices[i];

                if (i < (vertices.Count - 1))
                {
                    ind[i * 2] = i;
                    ind[i * 2 + 1] = i + 1;
                }
            }

            lineMesh = new Mesh();
            lineMesh.SetVertices(vert.ToList());
            lineMesh.SetIndices(ind, MeshTopology.Lines, 0);
            lineMesh.UploadMeshData(true);
        }

        private void CreateLineMaterial(out Material mat, Color color, bool lineDepthTest)
        {
            mat = new Material(Shader.Find("Hidden/Internal-Colored"));
            mat.color = color;
            mat.hideFlags = HideFlags.HideAndDontSave;
            //mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            //mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            //mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            //mat.SetInt("_ZWrite", 0);
            mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Disabled);
            //lineDepthTest ? (int)UnityEngine.Rendering.CompareFunction.LessEqual : (int)UnityEngine.Rendering.CompareFunction.Disabled);
        }

        public void Clear()
        {
            vertices.Clear();
            foreach (GameObject go in vObjects)
            {
                Destroy(go);
            }
            vObjects.Clear();
        }

        public void Render()
        {
            if (lineMesh == null) return;

            lineMaterial.SetPass(0);
            lineMaterial.color = color;
            Graphics.DrawMeshNow(lineMesh, parent.transform.localToWorldMatrix);
            //Graphics.DrawMesh(lineMesh, parent.transform.localToWorldMatrix, lineMaterial, LayerMask.NameToLayer("Default"));
        }
    }

    public GameObject prefab;

    [Header("Keys")]
    public KeyCode addPointToEndKey = KeyCode.LeftControl;
    public KeyCode removeLastPointKey = KeyCode.LeftAlt;
    public KeyCode modifierKey = KeyCode.LeftShift; /// addToMiddle / removeClosest
    [Space]
    public KeyCode clearAllKey = KeyCode.F5;
    [Space]
    public KeyCode polyLineToggleKey = KeyCode.P;
    public KeyCode boundsToggleKey = KeyCode.B;

    private bool modifier;
    private bool addToEnd;
    private bool addToMiddle;
    private bool removeLast;
    private bool removeClosest;

    private List<Polyline2D> polylines = new List<Polyline2D>();
    //private List<Vector2> vertices = new List<Vector2>();

    private bool createPolylineEvent;

    void Update()
    {
        //UpdateKeyboardInput();

        /// Add/Remove points
        if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyUp(KeyCode.Mouse0))
        {
            AddVertex();
            //if (addToMiddle)
            //{
            //    InsertPointInTheClosestSegment();
            //}
            //else if (addToEnd)
            //{
            //    AppendPointToTheEnd();
            //}
            //else if (removeClosest)
            //{
            //    RemoveClosestPoint();
            //}
            //else if (removeLast)
            //{
            //    RemoveLastPoint();
            //}
        }

        if (createPolylineEvent && Input.GetKeyUp(KeyCode.LeftControl))
        {
            createPolylineEvent = false;
            polylines.Last().UpdateMesh();
        }

        //if (Input.GetKeyUp(clearAllKey))
        //{
        //    ClearAll();
        //}

        /// Toggles
        //if (Input.GetKeyUp(polyLineToggleKey))
        //{
        //    showPolygonLine = !showPolygonLine;
        //}

        //if (Input.GetKeyUp(boundsToggleKey))
        //{
        //    showBoundingBox = !showBoundingBox;
        //}
    }

    private void UpdateKeyboardInput()
    {
        modifier = Input.GetKey(modifierKey);
        addToEnd = Input.GetKey(addPointToEndKey);
        addToMiddle = addToEnd && modifier;
        removeLast = !addToEnd && Input.GetKey(removeLastPointKey);
        removeClosest = removeLast && modifier;
    }

    private void AddVertex()
    {
        Polyline2D current;

        if (!createPolylineEvent)
        {
            createPolylineEvent = true;
            current = new Polyline2D(prefab, Color.HSVToRGB((float)(polylines.Count % 6) / 5f, 1f, 1f));
            polylines.Add(current);
        }
        else
        {
            current = polylines.Last();
        }

        Vector2 mPos = Input.mousePosition;
        int w = Screen.width;
        int h = Screen.height;

        if (mPos.x < 0 || mPos.x > w || mPos.y < 0 || mPos.y > h)
        {
            //Debug.Log("Out of screen bounds.");
            return;
        }

        float projSize = 2f * Camera.main.orthographicSize;
        Vector2 canvasSize = new Vector2(projSize * ((float)w / h), projSize);
        float x = (mPos.x / w) * canvasSize.x - canvasSize.x * 0.5f;
        float y = (mPos.y / h) * canvasSize.y - canvasSize.y * 0.5f;

        //Debug.Log(string.Format("MousePos: {0}, {1} || Screen: {2}, {3} || H-y: {4} || Final: {5}, {6}", mPos.x, mPos.y,
        //    w, h, (h - mPos.y), x, y));

        current.Add(x, y);
    }

    public void ClearAll()
    {
        foreach (Polyline2D p in polylines)
        {
            p.Clear();
        }

        polylines.Clear();
    }

    private void OnRenderObject()
    {
        foreach (Polyline2D p in polylines)
        {
            p.Render();
        }
    }
}
