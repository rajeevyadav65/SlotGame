using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>Connects the SlotMachine rules to the reels, lever and HUD.</summary>
    public sealed class SlotGameController : MonoBehaviour
    {
        [Header("Reels")]
        [SerializeField] private Reel[] reels;
        [SerializeField] private float firstReelSeconds = 0.9f;
        [SerializeField] private float reelStaggerSeconds = 0.3f;

        [Header("Lever")]
        [SerializeField] private LeverInput lever;
        [SerializeField] private Image leverImage;
        [SerializeField] private Sprite leverUp;
        [SerializeField] private Sprite leverDown;

        [Header("HUD")]
        [SerializeField] private Text creditsText;
        [SerializeField] private Text betText;
        [SerializeField] private Text winText;
        [SerializeField] private Text messageText;
        [SerializeField] private Button lowerBetButton;
        [SerializeField] private Button raiseBetButton;

        [Header("Out of credits popup")]
        [SerializeField] private GameObject popup;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        [Header("Feedback")]
        [SerializeField] private WinEffects effects;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private AudioSource spinLoop;
        [SerializeField] private AudioClip leverClip;
        [SerializeField] private AudioClip stopClip;
        [SerializeField] private AudioClip winClip;
        [SerializeField] private AudioClip jackpotClip;

        private Coroutine celebration;
        private readonly SlotMachine machine = new SlotMachine();
        private bool spinning;

        private void Awake()
        {
            lever.Pressed += TrySpin;
            lowerBetButton.onClick.AddListener(() => { machine.LowerBet(); RefreshHud(); });
            raiseBetButton.onClick.AddListener(() => { machine.RaiseBet(); RefreshHud(); });
            yesButton.onClick.AddListener(Restart);
            noButton.onClick.AddListener(() => popup.SetActive(false));
        }

        private void Start()
        {
            popup.SetActive(false);
            messageText.text = "Pull the lever\nor press SPACE\n(again to stop)";
            winText.text = "0";
            RefreshHud();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space) && !popup.activeSelf) TrySpin();
        }

        private void TrySpin()
        {
            if (spinning)
            {
                foreach (Reel reel in reels) reel.Hurry();  // second press: quick stop
                return;
            }

            int stake = machine.Bet;
            SpinResult result = machine.Spin();
            if (result == null)
            {
                popup.SetActive(true);  // broke: offer a restart
                return;
            }

            // A new spin cuts a celebration short instead of making the player wait.
            if (celebration != null) StopCoroutine(celebration);
            StartCoroutine(PlaySpin(result, stake));
        }

        private IEnumerator PlaySpin(SpinResult result, int stake)
        {
            spinning = true;
            winText.text = "0";
            messageText.text = "Good luck!";
            RefreshHud();
            // The rules have already settled this spin; keep the outcome hidden until the reels stop.
            int freeSpinsLeft = machine.FreeSpins - result.FreeSpinsAwarded;
            betText.text = freeSpinsLeft > 0 ? $"FREE x{freeSpinsLeft}" : $"BET {stake}";
            creditsText.text = (machine.Credits - result.Payout).ToString();

            StartCoroutine(PullLever());

            sfx.PlayOneShot(leverClip);
            spinLoop.Play();

            Coroutine last = null;
            for (int i = 0; i < reels.Length; i++)
                last = StartCoroutine(SpinReel(i, result.Reels[i]));
            yield return last;  // the last reel has the longest spin

            spinLoop.Stop();
            spinning = false;
            winText.text = result.Payout.ToString();
            messageText.text = DescribeResult(result);
            RefreshHud();
            if (result.IsWin) celebration = StartCoroutine(CelebrateWin(result.Reels[0]));
            if (!machine.CanSpin) popup.SetActive(true);
        }

        private IEnumerator SpinReel(int index, SlotSymbol target)
        {
            float seconds = firstReelSeconds + index * reelStaggerSeconds;
            yield return StartCoroutine(reels[index].SpinTo(target, seconds, 3 + index));
            sfx.PlayOneShot(stopClip);
        }

        private string DescribeResult(SpinResult result)
        {
            if (result.FreeSpinsAwarded > 0) return $"TRIPLE BAR!\n+{result.FreeSpinsAwarded} FREE SPINS";
            if (result.IsWin) return result.Reels[0] == SlotSymbol.Seven ? "JACKPOT!" : "YOU WIN!";
            return machine.FreeSpins > 0 ? "Free spin ready" : "Try again";
        }

        private IEnumerator PullLever()
        {
            leverImage.sprite = leverDown;
            yield return new WaitForSeconds(0.25f);
            leverImage.sprite = leverUp;
        }

        private IEnumerator CelebrateWin(SlotSymbol symbol)
        {
            const float Seconds = 1.6f;
            bool jackpot = symbol == SlotSymbol.Seven;
            sfx.PlayOneShot(jackpot ? jackpotClip : winClip);
            effects.Burst(jackpot ? 60 : 24, Seconds);

            for (float time = 0f; time < Seconds; time += Time.deltaTime)
            {
                float scale = 1f + 0.18f * Mathf.Abs(Mathf.Sin(time * Mathf.PI * 3f));
                foreach (Reel reel in reels) reel.SetHighlight(scale);
                yield return null;
            }
            foreach (Reel reel in reels) reel.SetHighlight(1f);
        }

        private void Restart()
        {
            popup.SetActive(false);
            machine.Reset();
            winText.text = "0";
            messageText.text = "Fresh credits.\nGood luck!";
            RefreshHud();
        }

        private void RefreshHud()
        {
            creditsText.text = machine.Credits.ToString();
            betText.text = machine.FreeSpins > 0 ? $"FREE x{machine.FreeSpins}" : $"BET {machine.Bet}";
            lowerBetButton.interactable = !spinning && machine.CanLowerBet;
            raiseBetButton.interactable = !spinning && machine.CanRaiseBet;
        }
    }
}
