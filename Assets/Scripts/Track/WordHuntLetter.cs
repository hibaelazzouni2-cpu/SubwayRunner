using System.Collections.Generic;
using UnityEngine;

public sealed class WordHuntLetter : MonoBehaviour
{
    private static readonly Dictionary<char, string> Glyphs = new()
    {
        ['T'] = "11111/00100/00100/00100/00100/00100/00100",
        ['E'] = "11111/10000/10000/11110/10000/10000/11111",
        ['C'] = "01111/10000/10000/10000/10000/10000/01111",
        ['H'] = "10001/10001/10001/11111/10001/10001/10001",
        ['N'] = "10001/11001/11001/10101/10011/10011/10001",
        ['O'] = "01110/10001/10001/10001/10001/10001/01110",
        ['L'] = "10000/10000/10000/10000/10000/10000/11111",
        ['G'] = "01111/10000/10000/10111/10001/10001/01111",
        ['I'] = "11111/00100/00100/00100/00100/00100/11111",
        ['S'] = "01111/10000/10000/01110/00001/00001/11110",
        ['M'] = "10001/11011/10101/10101/10001/10001/10001",
        ['R'] = "11110/10001/10001/11110/10100/10010/10001",
        ['V'] = "10001/10001/10001/10001/01010/01010/00100"
    };

    private WordHunt hunt;
    private Transform visual;
    private Mesh mesh;
    private Material gold;
    private char letter;
    private int letterIndex;

    internal static WordHuntLetter Create(WordHunt hunt)
    {
        var root = new GameObject("Word Hunt Letter");
        root.SetActive(false);
        var trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = .53f;
        var body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        var pickup = root.AddComponent<WordHuntLetter>();
        pickup.hunt = hunt;
        pickup.visual = new GameObject("Golden glyph").transform;
        pickup.visual.SetParent(root.transform, false);
        pickup.mesh = new Mesh { name = "Word Hunt glyph" };
        pickup.visual.gameObject.AddComponent<MeshFilter>().sharedMesh = pickup.mesh;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        pickup.gold = new Material(shader) { color = new Color(1f, .61f, .07f) };
        pickup.gold.SetFloat("_Metallic", .36f);
        pickup.gold.SetFloat("_Smoothness", .58f);
        pickup.gold.EnableKeyword("_EMISSION");
        pickup.gold.SetColor("_EmissionColor", new Color(1.15f, .46f, .045f));
        pickup.visual.gameObject.AddComponent<MeshRenderer>().sharedMaterial = pickup.gold;
        return pickup;
    }

    internal void Place(Transform chunk, Vector3 position, int index)
    {
        gameObject.SetActive(false);
        transform.SetParent(chunk, false);
        transform.SetLocalPositionAndRotation(position, Quaternion.identity);
        visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        letterIndex = index;
        char next = WordHunt.Letters[index];
        if (letter != next)
        {
            letter = next;
            BuildGlyph();
        }
        gameObject.SetActive(true);
    }

    private void Update()
    {
        visual.localPosition = Vector3.up * (.13f * Mathf.Sin(Time.time * 2.8f));
        visual.Rotate(Vector3.up, 90f * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isActiveAndEnabled && hunt.TryCollect(other, letterIndex))
        {
            RunnerAudio.Play(RunnerAudio.Cue.Letter);
            gameObject.SetActive(false);
        }
    }

    private void BuildGlyph()
    {
        string[] rows = Glyphs[letter].Split('/');
        var vertices = new List<Vector3>();
        var triangles = new List<int>();

        bool Filled(int x, int y) => x >= 0 && x < 5 && y >= 0 && y < rows.Length && rows[y][x] == '1';

        void Face(Vector3 origin, Vector3 u, Vector3 v)
        {
            int start = vertices.Count;
            vertices.Add(origin);
            vertices.Add(origin + u);
            vertices.Add(origin + u + v);
            vertices.Add(origin + v);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        const float cell = .15f;
        Vector3 right = Vector3.right * cell;
        Vector3 up = Vector3.up * cell;
        Vector3 depth = Vector3.forward * .18f;
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < 5; x++)
            {
                if (!Filled(x, y))
                {
                    continue;
                }
                var p = new Vector3((x - 2.5f) * cell, (2.5f - y) * cell, -.09f);
                Face(p, up, right);
                Face(p + depth, right, up);
                if (!Filled(x - 1, y)) Face(p, depth, up);
                if (!Filled(x + 1, y)) Face(p + right, up, depth);
                if (!Filled(x, y + 1)) Face(p, right, depth);
                if (!Filled(x, y - 1)) Face(p + up, depth, right);
            }
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
    }

    private void OnDestroy()
    {
        Destroy(mesh);
        Destroy(gold);
    }
}
