using UnityEngine;

public class AnimatorManager : MonoBehaviour
{

    Animator animator;


    private int horizontalHash, verticalHash;


    void Awake()
    {

        animator = GetComponent<Animator>();
        horizontalHash = Animator.StringToHash("Horizontal");
        verticalHash = Animator.StringToHash("Vertical");
    }


    public void UpdateAnimValues(
      float horizontalMovement,
      float verticalMovement, bool isSprinting)
    {
        float snappedHorizontal;
        float snappedVertical;


        #region Horizontal
        if (horizontalMovement > 0f &&
            horizontalMovement < 0.55f)
        {
            snappedHorizontal = 0.5f;
        }
        else if (horizontalMovement >= 0.55f)
        {
            snappedHorizontal = 1f;
        }
        else if (horizontalMovement < 0f &&
                 horizontalMovement > -0.55f)
        {
            snappedHorizontal = -0.5f;
        }
        else if (horizontalMovement <= -0.55f)
        {
            snappedHorizontal = -1f;
        }
        else
        {
            snappedHorizontal = 0f;
        }
        #endregion

        #region Vertical
        if (verticalMovement > 0f &&
            verticalMovement < 0.55f)
        {
            snappedVertical = 0.5f;
        }
        else if (verticalMovement >= 0.55f)
        {
            snappedVertical = 1f;
        }
        else if (verticalMovement < 0f &&
                 verticalMovement > -0.55f)
        {
            snappedVertical = -0.5f;
        }
        else if (verticalMovement <= -0.55f)
        {
            snappedVertical = -1f;
        }
        else
        {
            snappedVertical = 0f;
        }

        #endregion



        if (isSprinting)
        {
            snappedHorizontal = horizontalMovement;
            snappedVertical = 2;
        }


        animator.SetFloat(
            "Horizontal",
            snappedHorizontal,
            0.1f,
            Time.deltaTime
        );

        animator.SetFloat(
            "Vertical",
            snappedVertical,
            0.1f,
            Time.deltaTime
        );
    }





}