using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LoopRush.UI
{
    public enum MapNodeState
    {
        Locked,
        Available,
        Completed,
        Current
    }

    public class MapNode : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Button nodeButton;
        [SerializeField] private Image nodeImage;
        [SerializeField] private TextMeshProUGUI stageLabel;
        [SerializeField] private TextMeshProUGUI scoreLabel;

        [Header("State Colors")]
        [SerializeField] private Color lockedColor = new Color(0.3f, 0.3f, 0.3f, 1f);
        [SerializeField] private Color availableColor = new Color(0.2f, 0.8f, 0.2f, 1f);
        [SerializeField] private Color completedColor = new Color(0.5f, 0.5f, 1f, 1f);
        [SerializeField] private Color currentColor = new Color(1f, 0.8f, 0f, 1f);

        public int StageIndex { get; private set; }
        public int PathIndex { get; private set; }
        public MapNodeState State { get; private set; }

        public event Action<MapNode> OnNodeClicked;

        public void Initialize(int stageIndex, int pathIndex, int stageNumber, int requiredScore)
        {
            StageIndex = stageIndex;
            PathIndex = pathIndex;

            stageLabel.text = $"Stage {stageNumber}";
            scoreLabel.text = $"{requiredScore} pts";

            nodeButton.onClick.AddListener(() => OnNodeClicked?.Invoke(this));
        }

        public void SetState(MapNodeState state)
        {
            State = state;

            switch (state)
            {
                case MapNodeState.Locked:
                    nodeImage.color = lockedColor;
                    nodeButton.interactable = false;
                    break;
                case MapNodeState.Available:
                    nodeImage.color = availableColor;
                    nodeButton.interactable = true;
                    break;
                case MapNodeState.Completed:
                    nodeImage.color = completedColor;
                    nodeButton.interactable = false;
                    break;
                case MapNodeState.Current:
                    nodeImage.color = currentColor;
                    nodeButton.interactable = true;
                    break;
            }
        }
    }
}
