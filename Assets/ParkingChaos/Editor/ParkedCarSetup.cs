
using UnityEngine;
using UnityEditor;
using ParkingChaos;

public static class ParkedCarSetup
{
    [MenuItem("Tools/Parking Chaos/Setup Parked Cars")]
    public static void SetupParkedCars()
    {
        GameObject root = Selection.activeGameObject;

        if (root == null)
        {
            Debug.LogWarning("Selecciona ParkingSpots.");
            return;
        }

        int count = 0;

        foreach (Transform child in
                 root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name != "ParkedCar")
                continue;

            SpriteRenderer sprite =
                child.GetComponent<SpriteRenderer>();

            if (sprite == null || sprite.sprite == null)
                continue;

            BoxCollider2D collider =
                child.GetComponent<BoxCollider2D>();

            if (collider == null)
            {
                collider = Undo.AddComponent<BoxCollider2D>(
                    child.gameObject);
            }

            Undo.RecordObject(collider, "Configure Collider");

            collider.isTrigger = false;

            Bounds bounds = sprite.sprite.bounds;

            collider.offset = bounds.center;

            collider.size = new Vector2(
                bounds.size.x * 0.85f,
                bounds.size.y * 0.90f
            );

            if (child.GetComponent<ParkedCar>() == null)
            {
                Undo.AddComponent<ParkedCar>(
                    child.gameObject);
            }

            PrefabUtility.RecordPrefabInstancePropertyModifications(
                collider);

            count++;
        }

        Debug.Log(
            "Autos estacionados configurados: " + count);
    }
}
