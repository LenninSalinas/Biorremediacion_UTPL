using System;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

// Etiqueta de papel de una botella: código, zona, fecha y hora. BottleFill la añade sola a cada botella
// y se dibuja por código al rotularla, así que no hay que montar nada en los prefabs.
[DisallowMultipleComponent]
public class SampleLabel : MonoBehaviour
{
    // Medidas respecto a la botella, para que sirva en las tres que hay. El papel no la cubre entera:
    // por debajo y por los lados se tiene que ver el agua.
    private const float PaperHeight = 0.38f;    // alto del papel / alto de la botella
    private const float PaperCenter = 0.47f;    // altura de su centro / alto de la botella
    private const float PaperAngle = 84f;       // grados que rodea a la botella
    private const float PaperGap = 1.02f;       // radio del papel / radio de la botella
    private const float TextAngle = 68f;        // menos que el papel: en los bordes las letras se verían de lado
    private const float TextGap = 1.04f;
    private const float TextMargin = 0.08f;     // borde en blanco de arriba y abajo / alto del papel
    private const int PaperSegments = 16;

    // El texto se escribe en una hoja de 10 unidades de alto y se reduce: con medidas tan pequeñas
    // como las de la botella, TextMeshPro no ajusta bien el tamaño de letra.
    private const float SheetHeight = 10f;

    private static readonly Color PaperColor = Color.white;
    private static readonly Color InkColor = new Color(0.13f, 0.16f, 0.2f);

    private Transform paper;
    private Mesh paperMesh;
    private Material paperMaterial;
    private TextMeshPro text;
    private float textRadius;   // en las unidades de la hoja

    public WaterZone Zone { get; private set; }
    public SampleRecord Record { get; private set; }
    public bool HasLabel => Record != null;

    // Centro del papel en el espacio local de la botella. Solo cuando ya está rotulada.
    public Vector3 LocalCenter => paper.localPosition;

    // Rotula con la zona más cercana. Si se repite en otra zona, la etiqueta se corrige.
    public void LabelNearestZone()
    {
        WaterZone nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (WaterZone zone in FindObjectsByType<WaterZone>(FindObjectsSortMode.None))
        {
            float distance = zone.SqrDistanceTo(transform.position);
            if (distance >= nearestDistance) continue;
            nearest = zone;
            nearestDistance = distance;
        }
        if (nearest == null) return;

        Zone = nearest;
        string code = $"{Zone.ShortCode}-{SampleStorage.CountFrom(Zone.DisplayName) + 1:00}";
        Record = new SampleRecord(code, Zone.DisplayName, DateTime.Now);
        ShowText();
    }

    private void ShowText()
    {
        if (paper == null) CreatePaper();
        text.text = $"<size=70%><b>MUESTRA <nobr>{Record.Code}</nobr></b></size>\n{Record.Zone}\n{Record.LabeledAt:dd/MM/yyyy}\n{Record.LabeledAt:HH:mm}";
    }

    // El papel gira alrededor de la botella para que siempre se pueda leer.
    private void LateUpdate()
    {
        if (paper == null) return;

        Camera view = Camera.main;
        if (view == null) return;

        Vector3 toCamera = transform.InverseTransformPoint(view.transform.position) - paper.localPosition;
        float angle = Mathf.Atan2(toCamera.x, toCamera.z) * Mathf.Rad2Deg;
        paper.localRotation = Quaternion.Euler(0f, angle, 0f);
    }

    private void OnDestroy()
    {
        if (paperMesh != null) Destroy(paperMesh);
        if (paperMaterial != null) Destroy(paperMaterial);
    }

    // ───────────────────────── Construcción ─────────────────────────

    private void CreatePaper()
    {
        Bounds bottle = GetBottleBounds();
        float radius = Mathf.Max(bottle.extents.x, bottle.extents.z);
        float height = bottle.size.y * PaperHeight;

        var go = new GameObject("Etiqueta") { layer = gameObject.layer };
        paper = go.transform;
        paper.SetParent(transform, false);
        paper.localPosition = new Vector3(bottle.center.x, bottle.min.y + bottle.size.y * PaperCenter, bottle.center.z);

        // Sprites/Default siempre va incluido en la versión web. La cola 3001 lo dibuja después del vidrio.
        paperMaterial = new Material(Shader.Find("Sprites/Default")) { color = PaperColor, renderQueue = 3001 };
        paperMesh = CreatePaperMesh(radius * PaperGap, height);
        go.AddComponent<MeshFilter>().sharedMesh = paperMesh;
        var paperRenderer = go.AddComponent<MeshRenderer>();
        paperRenderer.sharedMaterial = paperMaterial;
        paperRenderer.shadowCastingMode = ShadowCastingMode.Off;
        paperRenderer.receiveShadows = false;

        CreateText(radius * TextGap, height);
    }

    // Trozo de cilindro que mira hacia +Z.
    private static Mesh CreatePaperMesh(float radius, float height)
    {
        var vertices = new Vector3[(PaperSegments + 1) * 2];
        var colors = new Color[vertices.Length];
        var triangles = new int[PaperSegments * 6];

        for (int i = 0; i <= PaperSegments; i++)
        {
            float angle = (i / (float)PaperSegments - 0.5f) * PaperAngle * Mathf.Deg2Rad;
            var side = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
            vertices[i * 2] = side + Vector3.down * (height * 0.5f);
            vertices[i * 2 + 1] = side + Vector3.up * (height * 0.5f);
            colors[i * 2] = colors[i * 2 + 1] = Color.white;
            if (i == PaperSegments) break;

            int vertex = i * 2, triangle = i * 6;
            triangles[triangle] = vertex;
            triangles[triangle + 1] = triangles[triangle + 4] = vertex + 1;
            triangles[triangle + 2] = triangles[triangle + 3] = vertex + 2;
            triangles[triangle + 5] = vertex + 3;
        }

        var mesh = new Mesh { name = "Etiqueta", vertices = vertices, colors = colors, triangles = triangles };
        mesh.RecalculateBounds();
        return mesh;
    }

    private void CreateText(float radius, float height)
    {
        float scale = height / SheetHeight;
        textRadius = radius / scale;
        float width = textRadius * TextAngle * Mathf.Deg2Rad;

        var go = new GameObject("Texto") { layer = gameObject.layer };
        go.transform.SetParent(paper, false);
        go.transform.localScale = Vector3.one * scale;

        text = go.AddComponent<TextMeshPro>();
        text.rectTransform.sizeDelta = new Vector2(width, SheetHeight * (1f - TextMargin * 2f));
        text.enableAutoSizing = true;
        text.fontSizeMin = 4f;
        text.fontSizeMax = 20f;
        text.alignment = TextAlignmentOptions.Left;
        text.color = InkColor;
        text.fontMaterial.renderQueue = 3002;   // encima del papel
        text.OnPreRenderText += WrapAroundBottle;
    }

    // TextMeshPro escribe en plano: cada letra se lleva a su sitio sobre el papel curvo.
    private void WrapAroundBottle(TMP_TextInfo info)
    {
        for (int i = 0; i < info.materialCount; i++)
        {
            Vector3[] vertices = info.meshInfo[i].vertices;
            for (int j = 0; j < info.meshInfo[i].vertexCount; j++)
            {
                float angle = vertices[j].x / textRadius;
                vertices[j] = new Vector3(-Mathf.Sin(angle) * textRadius, vertices[j].y, Mathf.Cos(angle) * textRadius);
            }
        }
    }

    // Caja de la pieza más alta (el envase, no el líquido), en el espacio local de la botella.
    private Bounds GetBottleBounds()
    {
        var tallest = new Bounds();
        foreach (MeshFilter part in GetComponentsInChildren<MeshFilter>())
        {
            if (part.sharedMesh == null) continue;

            Bounds mesh = part.sharedMesh.bounds;
            Matrix4x4 toBottle = transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
            var bounds = new Bounds(toBottle.MultiplyPoint3x4(mesh.center), Vector3.zero);
            for (int corner = 0; corner < 8; corner++)
            {
                var sign = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner >> 2) * 2 - 1);
                bounds.Encapsulate(toBottle.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, sign)));
            }
            if (bounds.size.y > tallest.size.y) tallest = bounds;
        }
        return tallest;
    }
}
