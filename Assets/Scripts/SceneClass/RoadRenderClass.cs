using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class RoadRenderClass : MonoBehaviour
{
    [Header("Spline Points")]
    [SerializeField] private bool useBuiltInSpline = true;
    [SerializeField] private List<Vector3> splinePoints = new List<Vector3>
    {
        new Vector3(0f, 0f, 0f),
        new Vector3(0f, 1.0f, 0f),
        new Vector3(0f, 2.2f, 0f),
        new Vector3(-2.0f, 2.2f, 0f),
        new Vector3(-2.0f, 1.0f, 0f),
        new Vector3(1.6f, 1.0f, 0f),
        new Vector3(1.6f, 2.4f, 0f),
        new Vector3(0.4f, 2.4f, 0f),
        new Vector3(0.4f, 3.6f, 0f),
        new Vector3(-1.8f, 3.6f, 0f),
        new Vector3(-1.8f, 4.7f, 0f),
        new Vector3(2.0f, 4.7f, 0f)
    };

    [Header("Road Shape")]
    [SerializeField] private float roadWidth = 2f;
    [SerializeField] private float surfaceHeight = 0.01f;
    [SerializeField] private int samplesPerSegment = 12;

    [Header("Material")]
    [SerializeField] private Material roadMaterial;
    [SerializeField] private Color roadColor = new Color(0.55f, 0.55f, 0.55f, 1f);

    [Header("Gizmos")]
    [SerializeField] private bool drawSplineGizmos = true;
    [SerializeField] private Color gizmoColor = new Color(0.15f, 1f, 0.25f, 1f);

    private readonly List<Vector3> sampledPoints = new List<Vector3>();
    private readonly List<Vector3> meshVertices = new List<Vector3>();
    private readonly List<Vector2> meshUvs = new List<Vector2>();
    private readonly List<int> meshTriangles = new List<int>();

    private Mesh roadMesh;
    private bool isDirty = true;

    private void OnEnable()
    {
        EnsureMesh();
        RebuildRoad();
    }

    private void OnDisable()
    {
        if (roadMesh == null)
        {
            return;
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            DestroyImmediate(roadMesh);
        }
        else
#endif
        {
            Destroy(roadMesh);
        }

        roadMesh = null;
    }

    private void OnValidate()
    {
        roadWidth = Mathf.Max(0.1f, roadWidth);
        surfaceHeight = Mathf.Max(0f, surfaceHeight);
        samplesPerSegment = Mathf.Max(2, samplesPerSegment);
        isDirty = true;
        EnsureMesh();
        RebuildRoad();
    }

    private void Update()
    {
        if (!isDirty)
        {
            return;
        }

        isDirty = false;
        RebuildRoad();
    }

    public void RebuildRoad()
    {
        EnsureMesh();

        sampledPoints.Clear();
        meshVertices.Clear();
        meshUvs.Clear();
        meshTriangles.Clear();

        IReadOnlyList<Vector3> sourcePoints = GetSourcePoints();
        if (sourcePoints == null || sourcePoints.Count < 2)
        {
            ClearMesh();
            return;
        }

        SampleSpline(sourcePoints);

        if (sampledPoints.Count < 2)
        {
            ClearMesh();
            return;
        }

        BuildRoadMesh();
        ApplyMaterial();
    }

    private IReadOnlyList<Vector3> GetSourcePoints()
    {
        return splinePoints;
    }

    private void EnsureMesh()
    {
        MeshFilter meshFilter = GetComponent<MeshFilter>();

        if (roadMesh == null)
        {
            roadMesh = new Mesh
            {
                name = "Generated Road Mesh"
            };
            roadMesh.MarkDynamic();
        }

        meshFilter.sharedMesh = roadMesh;
    }

    private void ApplyMaterial()
    {
        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();

        if (roadMaterial != null)
        {
            meshRenderer.sharedMaterial = roadMaterial;
            return;
        }

        Material loadedRoadMaterial = Resources.Load<Material>("materials/Road");
        if (loadedRoadMaterial != null)
        {
            meshRenderer.sharedMaterial = loadedRoadMaterial;
            return;
        }

        Shader shader = Shader.Find("Unlit/Color");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            return;
        }

        Material fallbackMaterial = new Material(shader)
        {
            color = roadColor
        };
        meshRenderer.sharedMaterial = fallbackMaterial;
    }

    private void ClearMesh()
    {
        if (roadMesh != null)
        {
            roadMesh.Clear();
        }
    }

    private void SampleSpline(IReadOnlyList<Vector3> controlPoints)
    {
        if (controlPoints == null || controlPoints.Count < 2)
        {
            return;
        }

        sampledPoints.Add(controlPoints[0]);

        for (int i = 0; i < controlPoints.Count - 1; i++)
        {
            Vector3 from = controlPoints[i];
            Vector3 to = controlPoints[i + 1];

            for (int step = 1; step <= samplesPerSegment; step++)
            {
                float t = (float)step / samplesPerSegment;
                Vector3 point = Vector3.Lerp(from, to, t);

                if (sampledPoints.Count == 0 || Vector3.Distance(sampledPoints[sampledPoints.Count - 1], point) > 0.0001f)
                {
                    sampledPoints.Add(point);
                }
            }
        }
    }

    private void BuildRoadMesh()
    {
        float halfWidth = roadWidth * 0.5f;
        int pointCount = sampledPoints.Count;

        meshVertices.Capacity = pointCount * 2;
        meshUvs.Capacity = pointCount * 2;
        meshTriangles.Capacity = (pointCount - 1) * 6;

        float totalDistance = 0f;
        for (int i = 1; i < pointCount; i++)
        {
            totalDistance += Vector3.Distance(sampledPoints[i - 1], sampledPoints[i]);
        }

        float cumulativeDistance = 0f;
        for (int i = 0; i < pointCount; i++)
        {
            Vector3 currentPoint = sampledPoints[i];
            Vector3 forward = GetForwardDirection(i);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 surfaceOffset = Vector3.up * surfaceHeight;

            Vector3 leftVertex = currentPoint - right * halfWidth + surfaceOffset;
            Vector3 rightVertex = currentPoint + right * halfWidth + surfaceOffset;

            meshVertices.Add(transform.InverseTransformPoint(leftVertex));
            meshVertices.Add(transform.InverseTransformPoint(rightVertex));

            float uvY = totalDistance <= 0.0001f ? 0f : cumulativeDistance / totalDistance;
            meshUvs.Add(new Vector2(0f, uvY));
            meshUvs.Add(new Vector2(1f, uvY));

            if (i < pointCount - 1)
            {
                cumulativeDistance += Vector3.Distance(sampledPoints[i], sampledPoints[i + 1]);
            }
        }

        for (int i = 0; i < pointCount - 1; i++)
        {
            int vertexIndex = i * 2;

            meshTriangles.Add(vertexIndex);
            meshTriangles.Add(vertexIndex + 2);
            meshTriangles.Add(vertexIndex + 1);

            meshTriangles.Add(vertexIndex + 1);
            meshTriangles.Add(vertexIndex + 2);
            meshTriangles.Add(vertexIndex + 3);
        }

        roadMesh.Clear();
        roadMesh.SetVertices(meshVertices);
        roadMesh.SetUVs(0, meshUvs);
        roadMesh.SetTriangles(meshTriangles, 0);
        roadMesh.RecalculateNormals();
        roadMesh.RecalculateBounds();
    }

    private Vector3 GetForwardDirection(int index)
    {
        if (index == 0)
        {
            return (sampledPoints[1] - sampledPoints[0]).normalized;
        }

        if (index == sampledPoints.Count - 1)
        {
            return (sampledPoints[index] - sampledPoints[index - 1]).normalized;
        }

        Vector3 forward = sampledPoints[index + 1] - sampledPoints[index - 1];
        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = sampledPoints[Mathf.Min(index + 1, sampledPoints.Count - 1)] - sampledPoints[Mathf.Max(index - 1, 0)];
        }

        return forward.normalized;
    }

    private void OnDrawGizmos()
    {
        if (!drawSplineGizmos)
        {
            return;
        }

        IReadOnlyList<Vector3> controlPoints = GetSourcePoints();
        if (controlPoints == null || controlPoints.Count < 2)
        {
            return;
        }

        Gizmos.color = gizmoColor;

        for (int i = 0; i < controlPoints.Count - 1; i++)
        {
            Vector3 a = transform.TransformPoint(controlPoints[i] + Vector3.up * surfaceHeight);
            Vector3 b = transform.TransformPoint(controlPoints[i + 1] + Vector3.up * surfaceHeight);
            Gizmos.DrawLine(a, b);
        }

        for (int i = 0; i < controlPoints.Count; i++)
        {
            Vector3 point = transform.TransformPoint(controlPoints[i] + Vector3.up * surfaceHeight);
            Gizmos.DrawSphere(point, 0.05f);
        }
    }
}
