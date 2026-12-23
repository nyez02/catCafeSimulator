using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CatCafe.UI
{
    /// <summary>
    /// Component Animation & Đóng mở chuẩn thương mại dùng chung cho mọi Popup/Modal:
    /// - Scale + Fade mượt bằng Time.unscaledDeltaTime (hoạt động kể cả khi đang Pause).
    /// - Hỗ trợ đóng nhanh bằng phím ESC.
    /// - Hỗ trợ bấm ra ngoài vùng tối nền (backdrop) để đóng popup (trừ dialog bên trong).
    /// </summary>
    [DisallowMultipleComponent]
    public class UIWindowAnimator : MonoBehaviour, IPointerClickHandler
    {
        [Header("Animation Settings")]
        public Transform dialogTransform;
        public float openDuration = 0.22f;
        public float closeDuration = 0.16f;
        public float startScale = 0.88f;

        [Header("Dismissal")]
        public bool closeOnEscape = true;
        public bool closeOnBackdropClick = true;

        public UnityEvent onClosedRequested;
        private Action runtimeCloseAction;

        private CanvasGroup canvasGroup;
        private Vector3 baseScale = Vector3.one;
        private bool baseCaptured;
        private Coroutine animRoutine;
        private bool isClosing;
        private int openedFrame = -1;

        private void Awake()
        {
            ResolveReferences();
        }

        private void ResolveReferences()
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
            if (dialogTransform == null)
            {
                Transform center = transform.Find("Center_Dialog");
                dialogTransform = center != null ? center : transform;
            }
            if (!baseCaptured && dialogTransform != null)
            {
                baseScale = dialogTransform.localScale;
                if (baseScale.sqrMagnitude < 0.0001f) baseScale = Vector3.one;
                baseCaptured = true;
            }
        }

        private static readonly System.Collections.Generic.List<UIWindowAnimator> ModalStack = new System.Collections.Generic.List<UIWindowAnimator>();

        private void OnEnable()
        {
            openedFrame = Time.frameCount;
            isClosing = false;
            ModalStack.Remove(this);
            ModalStack.Add(this);
        }

        private void OnDisable()
        {
            ModalStack.Remove(this);
        }

        private void Update()
        {
            if (!closeOnEscape || isClosing || !gameObject.activeInHierarchy) return;
            if (Time.frameCount == openedFrame) return;
            // Chỉ modal trên cùng trong ngăn xếp mới xử lý phím ESC
            if (ModalStack.Count > 0 && ModalStack[ModalStack.Count - 1] != this) return;

            bool escPressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (escPressed)
            {
                RequestClose();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!closeOnBackdropClick || isClosing || eventData == null) return;
            // Chỉ đóng khi người chơi bấm trực tiếp vào lớp nền tối ngoài dialog
            if (eventData.pointerPressRaycast.gameObject == gameObject ||
                eventData.pointerCurrentRaycast.gameObject == gameObject)
            {
                RequestClose();
            }
        }

        public void Show()
        {
            ResolveReferences();
            isClosing = false;
            openedFrame = Time.frameCount;
            gameObject.SetActive(true);
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;

            if (!gameObject.activeInHierarchy)
            {
                canvasGroup.alpha = 1f;
                if (dialogTransform != null) dialogTransform.localScale = baseScale;
                return;
            }

            if (animRoutine != null) StopCoroutine(animRoutine);
            animRoutine = StartCoroutine(AnimateRoutine(true));
        }

        public void RequestClose()
        {
            if (runtimeCloseAction != null)
            {
                runtimeCloseAction.Invoke();
                return;
            }
            if (onClosedRequested != null && onClosedRequested.GetPersistentEventCount() > 0)
            {
                onClosedRequested.Invoke();
                return;
            }
            Hide();
        }

        public void Hide(Action onComplete = null)
        {
            ResolveReferences();
            if (!gameObject.activeSelf)
            {
                onComplete?.Invoke();
                return;
            }

            isClosing = true;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            if (!gameObject.activeInHierarchy)
            {
                canvasGroup.alpha = 0f;
                if (dialogTransform != null) dialogTransform.localScale = baseScale;
                gameObject.SetActive(false);
                onComplete?.Invoke();
                return;
            }

            if (animRoutine != null) StopCoroutine(animRoutine);
            animRoutine = StartCoroutine(AnimateRoutine(false, onComplete));
        }

        private IEnumerator AnimateRoutine(bool showing, Action onComplete = null)
        {
            float dur = Mathf.Max(0.01f, showing ? openDuration : closeDuration);
            float elapsed = 0f;
            Vector3 fromScale = showing ? baseScale * startScale : baseScale;
            Vector3 toScale = showing ? baseScale : baseScale * startScale;
            float fromAlpha = showing ? 0f : canvasGroup.alpha;
            float toAlpha = showing ? 1f : 0f;

            if (dialogTransform != null) dialogTransform.localScale = fromScale;
            canvasGroup.alpha = fromAlpha;

            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float alphaT = showing ? UIAnimationHelper.EaseOutCubic(t) : UIAnimationHelper.EaseInCubic(t);
                float scaleT = showing ? UIAnimationHelper.EaseOutBack(t) : UIAnimationHelper.EaseInCubic(t);

                canvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, alphaT);
                if (dialogTransform != null)
                {
                    dialogTransform.localScale = Vector3.LerpUnclamped(fromScale, toScale, scaleT);
                }
                yield return null;
            }

            canvasGroup.alpha = toAlpha;
            if (dialogTransform != null) dialogTransform.localScale = baseScale;

            if (!showing)
            {
                isClosing = false;
                gameObject.SetActive(false);
            }
            animRoutine = null;
            onComplete?.Invoke();
        }

        public static UIWindowAnimator AttachTo(GameObject root, UnityAction customCloseAction = null, bool allowBackdropDismiss = true)
        {
            if (root == null) return null;
            UIWindowAnimator anim = root.GetComponent<UIWindowAnimator>();
            if (anim == null) anim = root.AddComponent<UIWindowAnimator>();
            anim.closeOnBackdropClick = allowBackdropDismiss;
            anim.closeOnEscape = true;
            if (customCloseAction != null)
            {
                anim.runtimeCloseAction = () => customCloseAction.Invoke();
            }
            return anim;
        }
    }
}
