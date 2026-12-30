
using UnityEngine;
using TMPro;
using System.Collections;

public class CutsceneManager : MonoBehaviour
{
    [Header("CAMERAS")]
    public GameObject[] Cameras = new GameObject[10];

    [Header("TEXTS")]
    public TMP_Text[] Texts = new TMP_Text[10];

    [Header("TYPING SETTINGS")]
    public float CharactersPerSecond = 30f;
    public float ExtraHoldTime = 1f;

    [Header("UI")]
    public GameObject CutSceneUI;
    public GameObject GameUI;

    [Header("TYPING SOUND")]
    public AudioSource AudioSource;
    public AudioClip TypingSound;

    // =====================================
    // START
    // =====================================

    void Start()
    {
        if (CutSceneUI != null)
            CutSceneUI.SetActive(true);

        if (GameUI != null)
            GameUI.SetActive(false);

        if (AudioSource != null)
        {
            AudioSource.clip = TypingSound;
            AudioSource.loop = true;
            AudioSource.playOnAwake = false;
        }

        StartCoroutine(PlayCutscene());
    }

    // =====================================
    // MAIN CUTSCENE
    // =====================================

    IEnumerator PlayCutscene()
    {
        foreach (GameObject cam in Cameras)
        {
            cam.SetActive(false);
        }

        foreach (TMP_Text txt in Texts)
        {
            txt.gameObject.SetActive(false);
        }

        for (int i = 0; i < Cameras.Length; i++)
        {
            Cameras[i].SetActive(true);
            Texts[i].gameObject.SetActive(true);

            yield return StartCoroutine(PlayCamera(i));

            Cameras[i].SetActive(false);
            Texts[i].gameObject.SetActive(false);
        }

        // =====================================
        // CUTSCENE FINISHED
        // =====================================

        if (CutSceneUI != null)
            CutSceneUI.SetActive(false);

        if (GameUI != null)
            GameUI.SetActive(true);

        Debug.Log("Cutscene Finished!");
    }

    // =====================================
    // CAMERA MOVEMENT + TEXT
    // =====================================

    IEnumerator PlayCamera(int index)
    {
        GameObject cam = Cameras[index];
        TMP_Text txt = Texts[index];

        Transform camTransform = cam.transform;

        Vector3 startPosition = camTransform.localPosition;
        Vector3 targetPosition = startPosition;

        Vector3 startRotation = camTransform.eulerAngles;
        Vector3 targetRotation = startRotation;

        // =================================
        // CAMERA TARGET POSITIONS
        // =================================

        switch (index)
        {
            case 0:
                targetRotation.x = -25f;
                break;

            case 1:
                targetPosition.x = 19f;
                targetPosition.z = -50f;
                break;

            case 2:
                targetPosition.x = 13f;
                targetPosition.z = -44f;
                break;

            case 3:
                targetPosition.x = 32f;
                break;

            case 4:
                targetPosition.x = 30f;
                break;

            case 5:
                targetPosition.x = 24f;
                break;

            case 6:
                targetPosition = new Vector3(25.8f, 3f, -57f);
                break;

            case 7:
                targetPosition = new Vector3(24.998f, 3.587f, -52.542f);
                break;

            case 8:
                targetPosition.z = -26f;
                break;

            case 9:
                targetPosition.z = -20f;
                break;
        }

        // =================================
        // TEXT SETTINGS
        // =================================

        string fullText = txt.text;
        txt.text = "";

        float typingDuration = CharactersPerSecond > 0f
            ? fullText.Length / CharactersPerSecond
            : 0f;

        // Typing + Hold = Total Movement Time
        float totalDuration = typingDuration + ExtraHoldTime;

        float elapsed = 0f;
        int displayedCharacters = 0;

        // =================================
        // MOVEMENT + TYPING
        // =================================

        while (elapsed < totalDuration)
        {
            // Movement Progress
            float movementProgress = totalDuration > 0f
                ? Mathf.Clamp01(elapsed / totalDuration)
                : 1f;

            // Camera Position
            camTransform.localPosition = Vector3.Lerp(
                startPosition,
                targetPosition,
                movementProgress
            );

            // Camera Rotation
            camTransform.rotation = Quaternion.Slerp(
                Quaternion.Euler(startRotation),
                Quaternion.Euler(targetRotation),
                movementProgress
            );

            // Text Typing
            int characters = Mathf.Min(
                Mathf.FloorToInt(elapsed * CharactersPerSecond),
                fullText.Length
            );

            if (characters != displayedCharacters)
            {
                displayedCharacters = characters;
                txt.text = fullText.Substring(0, displayedCharacters);
            }

            // Typing Sound
            if (elapsed < typingDuration && AudioSource != null)
            {
                if (!AudioSource.isPlaying && TypingSound != null)
                    AudioSource.Play();
            }
            else if (AudioSource != null && AudioSource.isPlaying)
            {
                AudioSource.Stop();
            }

            yield return null;

            elapsed += Time.deltaTime;
        }

        // =================================
        // FINAL POSITION
        // =================================

        txt.text = fullText;

        camTransform.localPosition = targetPosition;
        camTransform.rotation = Quaternion.Euler(targetRotation);

        if (AudioSource != null)
            AudioSource.Stop();
    }
}
