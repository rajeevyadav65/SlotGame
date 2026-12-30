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
        [SerializeField] private float firstReelSeconds = 1.6f;
        [SerializeField] private float reelStaggerSeconds = 0.6f;

        [Header("Lever")]
        [SerializeField] private Button leverButton;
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

        private readonly SlotMachine machine = new SlotMachine();
        private bool spinning;

        private void Awake()
        {
            leverButton.onClick.AddListener(TrySpin);
            lowerBetButton.onClick.AddListener(() => { machine.LowerBet(); RefreshHud(); });
            raiseBetButton.onClick.AddListener(() => { machine.RaiseBet(); RefreshHud(); });
            yesButton.onClick.AddListener(Restart);
            noButton.onClick.AddListener(() => popup.SetActive(false));
        }

        private void Start()
        {
            popup.SetActive(false);
            messageText.text = "Pull the lever\nor press SPACE";
            winText.text = "0";
            RefreshHud();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space) && !popup.activeSelf) TrySpin();
        }

        private void TrySpin()
        {
            if (spinning) return;

            SpinResult result = machine.Spin();
            if (result == null)
            {
                popup.SetActive(true);  // broke: offer a restart
                return;
            }

            StartCoroutine(PlaySpin(result));
        }

        private IEnumerator PlaySpin(SpinResult result)
        {
            spinning = true;
            winText.text = "0";
            messageText.text = "Good luck!";
            RefreshHud();
            // The payout is already in the balance; hide it until the reels stop.
            creditsText.text = (machine.Credits - result.Payout).ToString();

            StartCoroutine(PullLever());

            Coroutine last = null;
            for (int i = 0; i < reels.Length; i++)
            {
                last = StartCoroutine(reels[i].SpinTo(result.Reels[i], firstReelSeconds + i * reelStaggerSeconds, 5 + i * 2));
            }
            yield return last;  // the last reel has the longest spin

            winText.text = result.Payout.ToString();
            messageText.text = DescribeResult(result);
            RefreshHud();
            if (result.IsWin) yield return CelebrateWin();

            spinning = false;
            RefreshHud();
            if (!machine.CanSpin) popup.SetActive(true);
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
            yield return new WaitForSeconds(0.35f);
            leverImage.sprite = leverUp;
        }

        private IEnumerator CelebrateWin()
        {
            const float Seconds = 1.2f;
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
            leverButton.interactable = !spinning;
        }
    }
}
