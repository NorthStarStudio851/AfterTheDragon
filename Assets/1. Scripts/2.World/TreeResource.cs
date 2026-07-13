using UnityEngine;

public class TreeResource : MonoBehaviour
{
    public int health = 5;
    public void TakeHit(int damage)
    {
            health -= damage;

            if ( health <= 0 )
            {
                Fall();
            }
    }
   
        void Fall()
        {
            Rigidbody rb = gameObject.AddComponent<Rigidbody>();
            rb.AddForce(transform.forward * 2f, ForceMode.Impulse);

            Destroy(gameObject, 5f);    
        }

   
}
