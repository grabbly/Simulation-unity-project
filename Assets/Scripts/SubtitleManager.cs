using UnityEngine;
using TMPro;
using System.Collections;

// Manages on-screen subtitles for AI reasoning and important messages
public class SubtitleManager : MonoBehaviour
{
    public static SubtitleManager Instance { get; private set; }

    [Header("UI References")]
    [Tooltip("TextMeshPro component to display subtitles")]
    public TextMeshProUGUI subtitleText;

    [Header("Timing Configuration")]
    [Tooltip("Reference to TimingConfig. If null, uses default values.")]
    public TimingConfig timingConfig;
    
    [Header("Display Settings (Override TimingConfig if > 0)")]
    [Tooltip("How long subtitles stay on screen (0 = use TimingConfig)")]
    public float customDisplayDuration = 0f;
    
    [Tooltip("Fade out duration (0 = use TimingConfig)")]
    public float customFadeOutDuration = 0f;

    private Coroutine _currentSubtitle;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        
        // Load TimingConfig if not assigned
        if (timingConfig == null)
        {
            timingConfig = TimingConfig.Instance;
        }

        if (subtitleText != null)
        {
            subtitleText.text = "";
            var canvasGroup = subtitleText.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
        }
    }

    public void ShowSubtitle(string text, float duration = 0f)
    {
        if (subtitleText == null)
        {
            Debug.LogWarning("SubtitleManager: subtitleText is not assigned!");
            return;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        if (_currentSubtitle != null)
        {
            StopCoroutine(_currentSubtitle);
        }

        // Use custom duration if set, otherwise use TimingConfig, otherwise default 5s
        float displayDuration = customDisplayDuration > 0 
            ? customDisplayDuration 
            : (timingConfig != null ? timingConfig.subtitleDisplayDuration : 5f);
        float actualDuration = duration > 0 ? duration : displayDuration;
        _currentSubtitle = StartCoroutine(DisplaySubtitleCoroutine(text, actualDuration, 0f));
    }
    
    public void ShowSubtitleDelayed(string text, float delay, float duration = 0f)
    {
        if (subtitleText == null)
        {
            Debug.LogWarning("SubtitleManager: subtitleText is not assigned!");
            return;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        if (_currentSubtitle != null)
        {
            StopCoroutine(_currentSubtitle);
        }

        // Use custom duration if set, otherwise use TimingConfig, otherwise default 5s
        float displayDuration = customDisplayDuration > 0 
            ? customDisplayDuration 
            : (timingConfig != null ? timingConfig.subtitleDisplayDuration : 5f);
        float actualDuration = duration > 0 ? duration : displayDuration;
        _currentSubtitle = StartCoroutine(DisplaySubtitleCoroutine(text, actualDuration, delay));
    }

    private IEnumerator DisplaySubtitleCoroutine(string text, float duration, float initialDelay)
    {
        // Wait for initial delay before showing subtitle
        if (initialDelay > 0f)
        {
            yield return new WaitForSeconds(initialDelay);
        }
        
        subtitleText.text = text;
        
        var canvasGroup = subtitleText.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
        }
        else
        {
            // Fallback: set color alpha if no CanvasGroup
            var color = subtitleText.color;
            color.a = 1f;
            subtitleText.color = color;
        }

        yield return new WaitForSeconds(duration);

        // Fade out - use custom if set, otherwise TimingConfig, otherwise default 0.5s
        float fadeOutDuration = customFadeOutDuration > 0 
            ? customFadeOutDuration 
            : (timingConfig != null ? timingConfig.subtitleFadeOutDuration : 0.5f);
        if (canvasGroup != null)
        {
            float elapsed = 0f;
            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOutDuration);
                yield return null;
            }
            canvasGroup.alpha = 0f;
        }
        else
        {
            // Fallback fade
            float elapsed = 0f;
            var color = subtitleText.color;
            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.deltaTime;
                color.a = Mathf.Lerp(1f, 0f, elapsed / fadeOutDuration);
                subtitleText.color = color;
                yield return null;
            }
            color.a = 0f;
            subtitleText.color = color;
        }

        subtitleText.text = "";
        _currentSubtitle = null;
    }

    public void HideSubtitle()
    {
        if (_currentSubtitle != null)
        {
            StopCoroutine(_currentSubtitle);
            _currentSubtitle = null;
        }

        if (subtitleText != null)
        {
            subtitleText.text = "";
            var canvasGroup = subtitleText.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
            else
            {
                var color = subtitleText.color;
                color.a = 0f;
                subtitleText.color = color;
            }
        }
    }
}
