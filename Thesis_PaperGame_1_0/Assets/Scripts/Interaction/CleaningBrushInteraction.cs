using System.Collections;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.VFX;

public class CleaningBrushInteraction : MonoBehaviour, IInteractable
{
    // SOME TEMP HARDCODED ELEMENTS TO FIX LATER.
    // -------------------------------------
    [Header("Input:")]
    [Space(10)]
    // INPUT
    [SerializeField] PlayerInput playerInput;
    [SerializeField] CharacterController characterController;
    [SerializeField] InteractionSystem interactionSystem;

    [Header("Canvas Components:")]
    [Space(10)]
    // INPUT VISUAL PROMPT
    [SerializeField] GameObject interactPrompt;
    [SerializeField] GameObject cleaningScreen;
    // MOUSE VISUALS
    public float speed = 8.0f;
    public float distFromCamera = 5.0f;
    public GameObject effect;

    [Header("Ink Components:")]
    [Space(10)]
    // Gets all of the components materials.
    [SerializeField] Material[] inkMaterials;
    [SerializeField] Renderer[] inkSpreadRenderers;
    [SerializeField] Renderer[] inkRenderers;
    [SerializeField] Renderer[] inkBaseRenderers;

    [Header("Visual Feedback:")]
    [Space(10)]
    [SerializeField] VisualEffect interactHover;
    [SerializeField] VisualEffect mouseScrub;
    [SerializeField] VisualEffect inkSplash;

    [Header("Cameras:")]
    [Space(10)]
    // INTERACTION CAM AND PRIORITY
    [SerializeField] public CinemachineCamera interactCam; // Camera to change to upon interacting.
    [SerializeField] int interactPriorityNum; // Priority Number that is HIGHER THAN the standard CameraChangesManager priority number ->
    // <- This way the interact can switch to the new camera while preserving the camera switches from zone colliders.

    [Space(10)]

    [Header("Interaction Parameters:")]
    [Space(10)]
    // BOOLS
    [HideInInspector] bool interactDone = false;
    [HideInInspector] public bool withinInteract = false;
    // MOUSE
    [HideInInspector] bool holdingMouse;
    [HideInInspector] private float targetDistance = 0f;
    [HideInInspector] private float virtualDistance = 0f;
    [HideInInspector] private float maxDistance;
    [SerializeField] float sensitivity = 0.5f;
    // -------------------------------------

    // Specific INK interaction outcomes using my interaction system as structure:

    // --- INTERACT ---
    public void Interact()
    {
        // Ensures the input visual prompt is turned off upon interacting.
        interactPrompt.SetActive(false);
        // Call VFX Graph event.
        interactHover.SendEvent("OffHover");

        // Changes the game state.
        GameStateController.instance.ChangeState("MOUSE");
        Debug.Log($"State: {GameStateController.instance.gstate.state.ToString()}");

        if (!interactDone)
        {
            withinInteract = true;

            // Switches to new camera.
            interactCam.Priority = interactPriorityNum;

            cleaningScreen.SetActive(true);

            //MovePlayerPosition();
        }
    }


    // --- ON HOVER ---
    public void OnHover()
    {
        if (!withinInteract)
        {
            // Call VFX Graph event.
            interactHover.SendEvent("OnHover");

            // Turns on the canvas component when the mouse hovers.
            interactPrompt.SetActive(true);
        }
    }


    // --- ON HOVER EXIT ---
    public void OnHoverExit()
    {
        // Call VFX Graph event.
        interactHover.SendEvent("OffHover");

        // Turns off canvas component when the mouse leaves.
        interactPrompt.SetActive(false);
    }


    // --- UPDATE ---
    public void Update()
    {
        // Sets the game state qualities.
        // I will likely move this in the future.
        if (GameStateController.instance.gstate.state == GameState.gameState.MOUSE)
        {
            playerInput.actions.FindAction("Move").Disable();
            playerInput.actions.FindAction("Run").Disable();
            playerInput.actions.FindAction("Jump").Disable();
        }

        if(GameStateController.instance.gstate.state == GameState.gameState.NORMAL)
        {
            playerInput.actions.FindAction("Move").Enable();
            playerInput.actions.FindAction("Run").Enable();
            playerInput.actions.FindAction("Jump").Enable();
        }

        if (withinInteract)
        {
            VisualInteraction();

            if (holdingMouse)
            {
                mouseScrub.SendEvent("MouseScrub");
            }
            else
            {
                mouseScrub.SendEvent("StopScrub");
            }
        }
    }


    // --- VISUAL INTERACTION ---
    void VisualInteraction()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            holdingMouse = true;
            Debug.Log("Holding Mouse");
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            holdingMouse = false;
            mouseScrub.SendEvent("StopScrub");
            Debug.Log("Released Mouse");
        }

        if (holdingMouse && Mouse.current.leftButton.isPressed)
        {
            // NOTE: Sensitivity currently not really working.. will work on later;
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            virtualDistance += mouseDelta.magnitude * sensitivity;
            virtualDistance = Mathf.Max(0f, virtualDistance);

            maxDistance = targetDistance > 0f ? targetDistance : Screen.width / 3;

            float alphaClipValue = Mathf.InverseLerp(0f, maxDistance, virtualDistance);


            foreach (Renderer inkRend in inkRenderers)
            {
                inkMaterials[0] = inkRend.material;
                inkMaterials[0].SetFloat("_AlphaClipThreshold", alphaClipValue + 0.165f);
            }
            foreach (Renderer inkTopRend in inkBaseRenderers)
            {
                inkMaterials[1] = inkTopRend.material;
                inkMaterials[1].SetFloat("_AlphaClipThreshold", alphaClipValue);
            }
            foreach (Renderer inkSpreadRend in inkSpreadRenderers)
            {
                inkMaterials[2] = inkSpreadRend.material;
                inkMaterials[2].SetFloat("_MaskSpread", alphaClipValue + 0.2f);
            }
            

            if (alphaClipValue > 0.4f) inkSplash.SendEvent("InkFinished");
            if (alphaClipValue > 0.775f) interactDone = true;

            // MOUSE SCRUBBING VISUALS:
            Vector3 mousePosition = Mouse.current.position.ReadValue();
            mousePosition.z = distFromCamera;
            Vector3 mouseScreenToWorld = Camera.main.ScreenToWorldPoint(mousePosition);
            effect.transform.position = mouseScreenToWorld;
        }

        if (interactDone)
        {
            holdingMouse = false;
            StartCoroutine(Wait());
        }
    }

    // --- WAIT --- 
    IEnumerator Wait()
    {
        yield return new WaitForSeconds(.5f);
        interactDone = true;

        if (interactDone)
        {
            cleaningScreen.SetActive(false);

            // Changes game state back to normal.
            GameStateController.instance.ChangeState("NORMAL");
            Debug.Log($"State: {GameStateController.instance.gstate.state.ToString()}");
            playerInput.actions.FindAction("Move").Enable();
            playerInput.actions.FindAction("Run").Enable();
            playerInput.actions.FindAction("Jump").Enable();

            interactCam.Priority = 0;

            withinInteract = false;
            interactDone = false;
        }

        // Ink interaction is complete an turns off the object!
        if(!interactDone && GameStateController.instance.gstate.state == GameState.gameState.NORMAL)
        {
            gameObject.SetActive(false);
        }
    }

}
