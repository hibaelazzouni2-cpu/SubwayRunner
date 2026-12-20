using UnityEngine;

internal sealed class TrainWalkableSurface : MonoBehaviour { }

internal static class RailwayTrain
{
    internal const float BodyHalfWidth = .91f;
    internal const float CoachLength = 6.4f;
    private const float RoofThickness = .14f;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    internal static GameObject PrepareExisting(GameObject visual, bool hasRamp)
    {
        var wrapper = new GameObject(visual.name);
        wrapper.SetActive(false);
        wrapper.transform.SetParent(visual.transform.parent, false);
        visual.transform.SetParent(wrapper.transform, false);
        BoxCollider body = FindBody(visual);
        Bounds carriage = BoundsIn(body, wrapper.transform);
        DisableColliders(body.gameObject);
        AddSurfaces(wrapper.transform, carriage);
        RailwayStreetArt.DecorateTrain(wrapper.transform, carriage, hasRamp ? 3 : 1);

        if (hasRamp)
        {
            float minimumRun = Mathf.Max(5.8f, carriage.max.y * 2.2f);
            float entrance = carriage.min.z - minimumRun;
            foreach (MeshCollider oldRamp in visual.GetComponentsInChildren<MeshCollider>(true))
            {
                if (oldRamp.gameObject.name != "Approach ramp")
                {
                    continue;
                }

                if (oldRamp.sharedMesh != null)
                {
                    Bounds ramp = BoundsIn(oldRamp.sharedMesh.bounds, oldRamp.transform, wrapper.transform);
                    entrance = Mathf.Min(entrance, ramp.min.z);
                }
                oldRamp.enabled = false;
                foreach (Renderer part in oldRamp.GetComponentsInChildren<Renderer>(true))
                {
                    part.enabled = false;
                }
                break;
            }

            AddRamp(wrapper.transform, carriage.center.x, entrance, carriage.min.z + .05f, carriage.max.y);
        }

        visual.SetActive(true);
        return wrapper;
    }

    internal static BoxCollider FindBody(GameObject train)
    {
        foreach (BoxCollider collider in train.GetComponentsInChildren<BoxCollider>(true))
        {
            if (collider.CompareTag("TrainBody"))
            {
                return collider;
            }
        }
        return null;
    }

    internal static Bounds BoundsIn(BoxCollider collider, Transform reference) =>
        BoundsIn(new Bounds(collider.center, collider.size), collider.transform, reference);

    private static Bounds BoundsIn(Bounds local, Transform source, Transform reference)
    {
        Matrix4x4 matrix = reference.worldToLocalMatrix * source.localToWorldMatrix;
        Vector3 middle = matrix.MultiplyPoint3x4(local.center);
        Vector3 extent = local.extents;
        Vector3 extents = new(
            Mathf.Abs(matrix.m00) * extent.x + Mathf.Abs(matrix.m01) * extent.y + Mathf.Abs(matrix.m02) * extent.z,
            Mathf.Abs(matrix.m10) * extent.x + Mathf.Abs(matrix.m11) * extent.y + Mathf.Abs(matrix.m12) * extent.z,
            Mathf.Abs(matrix.m20) * extent.x + Mathf.Abs(matrix.m21) * extent.y + Mathf.Abs(matrix.m22) * extent.z);
        return new Bounds(middle, extents * 2f);
    }

    internal static void DisableColliders(GameObject root)
    {
        foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = false;
        }
    }

    internal static void AddSurfaces(Transform root, Bounds carriage)
    {
        var body = new GameObject("Solid train body") { tag = "TrainBody" };
        body.transform.SetParent(root, false);
        var solid = body.AddComponent<BoxCollider>();
        var size = carriage.size;
        solid.center = carriage.center - Vector3.up * (RoofThickness * .5f);
        solid.size = new Vector3(size.x, size.y - RoofThickness, size.z);

        var roof = new GameObject("Walkable train roof");
        roof.transform.SetParent(root, false);
        roof.AddComponent<TrainWalkableSurface>();
        var walkable = roof.AddComponent<BoxCollider>();
        walkable.center = new Vector3(carriage.center.x, carriage.max.y - RoofThickness * .5f, carriage.center.z);
        walkable.size = new Vector3(size.x, RoofThickness, size.z);
    }

    internal static void AddRamp(Transform root, float laneX, float start, float end, float top) =>
        RampWagon.Build(root, laneX, start, end, top);

    internal static void ApplyPaint(MeshRenderer renderer, Color paint)
    {
        var tint = new MaterialPropertyBlock();
        tint.SetColor(BaseColor, paint);
        renderer.SetPropertyBlock(tint, 0);
    }
}
