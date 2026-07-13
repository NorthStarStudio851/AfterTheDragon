using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    public float  hitRange = 3f;
    public int hitDamage   = 1;

    void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Hit();
        }
    }

    void Hit()
    {
Ray ray = new Ray(transform.position + Vector3.up * 1.5f, transform.forward);

if (Physics.Raycast(ray, out RaycastHit info, hitRange))
{
    TreeResource tree = info.collider.GetComponent<TreeResource>();

    if (tree != null)
    {
        tree.TakeHit(hitDamage);
    }
}

    }
 }
