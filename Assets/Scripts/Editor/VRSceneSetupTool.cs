using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class VRSceneSetupTool
{
    [MenuItem("Tools/VR Lab/Zrób zaznaczone obiekty chwytalne (XR Grab)")]
    public static void MakeSelectedObjectsGrabbable()
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected == null || selected.Length == 0)
        {
            EditorUtility.DisplayDialog("VR Lab", "Zaznacz najpierw co najmniej jeden obiekt w Hierarchy.", "OK");
            return;
        }

        int count = 0;
        foreach (GameObject go in selected)
        {
            Undo.RegisterFullObjectHierarchyUndo(go, "Make VR Grabbable");

            MeshCollider[] meshColliders = go.GetComponentsInChildren<MeshCollider>(true);
            foreach (MeshCollider mc in meshColliders)
            {
                mc.convex = true;
            }

            if (go.GetComponentInChildren<Collider>(true) == null)
            {
                Undo.AddComponent<BoxCollider>(go);
            }

            Rigidbody rb = go.GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = Undo.AddComponent<Rigidbody>(go);
            }
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.useGravity = true;

            XRGrabInteractable grab = go.GetComponent<XRGrabInteractable>();
            if (grab == null)
            {
                grab = Undo.AddComponent<XRGrabInteractable>(go);
            }
            grab.useDynamicAttach = true;
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.throwOnDetach = true;
            grab.smoothPosition = true;
            grab.smoothRotation = true;

            EditorUtility.SetDirty(go);
            count++;
        }

        Debug.Log($"[VR Lab] Skonfigurowano {count} obiekt(ów) jako chwytalne (XRGrabInteractable + Rigidbody + convex Collider).");
    }
}
