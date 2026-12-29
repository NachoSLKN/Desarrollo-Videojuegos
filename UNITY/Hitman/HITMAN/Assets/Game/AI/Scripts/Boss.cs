using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class Boss : MonoBehaviour
{
    public float health = 100;
     Animator animator;

    private bool isDead = false;
    public AudioSource audioSource;
    public AudioClip endSound; 


    void Start()
    {
        animator = GetComponent<Animator>();
    }
    public void characterHitDamage(float takeDamage)
    {
        if(isDead) return;

        health -= takeDamage;

        if (health <= 0)
        {

            animator.SetTrigger("Die");
            characterDie();
        }
    }

    private void characterDie()
    {
        Debug.Log("ENTRANDO EN CHARACTERDIE DEL BOSS");

        if (audioSource == null)
        {
            Debug.LogError("BOSS: AUDIOSOURCE ES NULL");
            return;
        }

        if (endSound == null)
        {
            Debug.LogError("BOSS: ENDSOUND ES NULL");
            return;
        }

        Debug.Log("BOSS: REPRODUCIENDO " + endSound.name);

        audioSource.PlayOneShot(endSound);
        StartCoroutine(ReturnToMainMenu());

        Debug.Log("BOSS: isPlaying = " + audioSource.isPlaying);
    }

    private IEnumerator ReturnToMainMenu()
    {
        // Esperamos exactamente la duración completa del audio final
        yield return new WaitForSeconds(endSound.length);

        SceneManager.LoadScene("MainMenu");
    }
}

