using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class attackTrigger : MonoBehaviour
{
    public Animator anim;

    // Start is called before the first frame update
    void Start()
    {
        if (anim == null)
        {
            anim = GetComponentInParent<Animator>();
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Bullattack bull = GetComponentInParent<Bullattack>();
            if (bull != null)
            {
                bull.NotifyPlayerDetected(other.gameObject);
                return;
            }

            if (anim != null)
            {
                anim.SetTrigger("attack");
            }
        }
    }
}
