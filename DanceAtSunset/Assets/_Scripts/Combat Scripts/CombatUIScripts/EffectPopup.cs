using System.Collections;
using Alchemy.Inspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EffectPopup : MonoBehaviour
{
    [SerializeField] private Image effectIcon;
    [SerializeField] private TextMeshProUGUI effectName;

    [FoldoutGroup("Animation Parameters")]
    [SerializeField] private AnimationCurve verticalMovementCurve;

    private CanvasGroup canvasGroup;
    private Camera playerCam;

    public void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    public void Initialize(IEffect<IDamagable> effect)
    {
        if(playerCam == null)
            playerCam = Camera.main;

        effectIcon.sprite = effect.EffectIcon;
        effectName.text = effect.EffectName;

        gameObject.SetActive(true);

        StartCoroutine(AnimateUp());
        StartCoroutine(FadeAlpha());
    }

    private void LateUpdate()
    {
        //Vector3 lookVector = playerCam.transform.position - transform.position;
        //Quaternion lookRotation = Quaternion.LookRotation(-lookVector, playerCam.transform.up);

        //transform.rotation = lookRotation;
        transform.rotation = playerCam.transform.rotation;
    }

    private IEnumerator AnimateUp()
    {
        float progress = 0f;
        while (progress < 1f)
        {
            yield return null;

            progress += Time.deltaTime / 1.5f;

            transform.position = new Vector3(transform.position.x,
                Mathf.Lerp(.5f, 1.5f, verticalMovementCurve.Evaluate(progress)), transform.position.z);
        }
    }

    private IEnumerator FadeAlpha()
    {
        float progress = 0f;
        while (progress < 1f)
        {
            yield return null;

            progress += Time.deltaTime / .25f;

            canvasGroup.alpha = Mathf.Lerp(0f, 1f, progress);
        }

        yield return new WaitForSeconds(1f);

        progress = 0f;
        while (progress < 1f)
        {
            yield return null;

            progress += Time.deltaTime / .25f;

            canvasGroup.alpha = Mathf.Lerp(1f, 0f, progress);
        }

        gameObject.SetActive(false);
    }
}
