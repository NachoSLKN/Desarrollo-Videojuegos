using UnityEngine;

public class CutSceneController : MonoBehaviour
{
    public GameObject playerCamera;

    public GameObject camera1;
    public GameObject camera2;

    [Header("Anim Ref")]
    private Animator animCamera1;
    private Animator animCamera2;

    private bool camera1Finished = false;
    private bool camera2Finished = false;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip startSound;


    void Start()
    {
        animCamera1 = camera1.GetComponent<Animator>();
        animCamera2 = camera2.GetComponent<Animator>();

        ActivateCamera(camera1);

        playerCamera.SetActive(false);

        if (audioSource != null && startSound != null)
        {
            Debug.Log("Reproduciendo audio: " + startSound.name);

            audioSource.PlayOneShot(startSound);
        }
        else
        {
            Debug.LogWarning("Falta AudioSource o StartSound en CutSceneController.");
        }
    }


    void ActivateCamera(GameObject cameraToActivate)
    {
        camera1.SetActive(cameraToActivate == camera1);
        camera2.SetActive(cameraToActivate == camera2);

        if (cameraToActivate == camera1)
        {
            camera1Finished = false;
        }

        if (cameraToActivate == camera2)
        {
            camera2Finished = false;
        }
    }


    void Update()
    {
        // Termina la primera cámara
        if (
            camera1.activeSelf &&
            !camera1Finished &&
            animCamera1.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1 &&
            !animCamera1.IsInTransition(0)
        )
        {
            camera1Finished = true;

            ActivateCamera(camera2);
        }


        // Termina la segunda cámara
        if (
            camera2.activeSelf &&
            !camera2Finished &&
            animCamera2.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1 &&
            !animCamera2.IsInTransition(0)
        )
        {
            camera2Finished = true;

            camera2.SetActive(false);

            playerCamera.SetActive(true);
        }
    }
}