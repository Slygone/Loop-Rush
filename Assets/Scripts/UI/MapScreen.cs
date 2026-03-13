using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LoopRush.Core;
using LoopRush.Data;
using System.Collections;

namespace LoopRush.UI
{
    public class MapScreen : MonoBehaviour
    {
        private const int BranchCount = 4;

        [Header("References")]
        [SerializeField] private Transform nodeContainer;
        [SerializeField] private GameObject mapNodePrefab;
        [SerializeField] private Button backButton;

        [Header("Layout")]
        [SerializeField] private float columnSpacing = 200f;
        [SerializeField] private float rowSpacing = 120f;
        [SerializeField] private float verticalPadding = 80f;

        [Header("Line Drawing")]
        [SerializeField] private GameObject linePrefab;
        [SerializeField] private Color lineColor = new Color(1f, 1f, 1f, 0.4f);
        [SerializeField] private float lineWidth = 4f;

        [Header("Scroll")]
        [SerializeField] private ScrollRect scrollRect;

        [Header("Info Display")]
        [SerializeField] private TextMeshProUGUI trackNameText;
        [SerializeField] private TextMeshProUGUI currentStageText;

        private RunState _runState;
        private TrackData _track;
        private List<List<MapNode>> _nodeGrid = new List<List<MapNode>>();

        private void Start()
        {
            _runState = RunStateManager.Current;
            _track = GameData.Tracks[_runState.SelectedTrackId];

            trackNameText.text = _track.Name;
            currentStageText.text = $"Stage {_runState.CurrentStage} / {_track.Stages.Count}";

            backButton.onClick.AddListener(OnBack);

            SetupContainer();
            GenerateMap();
            UpdateNodeStates();
            StartCoroutine(ScrollToStart());
        }

        private void SetupContainer()
        {
            RectTransform rt = nodeContainer.GetComponent<RectTransform>();

            // Force point-anchor at bottom-center so sizeDelta is absolute size
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);

            // Remove any ContentSizeFitter that would override our size
            var fitter = nodeContainer.GetComponent<ContentSizeFitter>();
            if (fitter != null)
                Destroy(fitter);

            // Ensure ScrollRect knows this is its content
            if (scrollRect != null)
            {
                scrollRect.content = rt;
                scrollRect.horizontal = false;
                scrollRect.vertical = true;
                scrollRect.movementType = ScrollRect.MovementType.Elastic;
                scrollRect.inertia = true;
            }
        }

        private IEnumerator ScrollToStart()
        {
            yield return null;
            yield return null;

            ResizeContainer();

            Canvas.ForceUpdateCanvases();

            if (scrollRect != null)
            {
                scrollRect.StopMovement();
                scrollRect.verticalNormalizedPosition = 0f;

                // Also force content position directly — Y=0 means bottom of content at bottom of viewport
                Vector2 pos = scrollRect.content.anchoredPosition;
                scrollRect.content.anchoredPosition = new Vector2(pos.x, 0f);
            }

            // Re-apply after one more frame to override any ScrollRect corrections
            yield return null;
            if (scrollRect != null)
            {
                scrollRect.StopMovement();
                scrollRect.verticalNormalizedPosition = 0f;
                Vector2 pos = scrollRect.content.anchoredPosition;
                scrollRect.content.anchoredPosition = new Vector2(pos.x, 0f);

                Debug.Log($"[MapScreen] Final scroll pos={scrollRect.verticalNormalizedPosition}, contentY={scrollRect.content.anchoredPosition.y}");
            }
        }

        private void GenerateMap()
        {
            for (int stageIdx = 0; stageIdx < _track.Stages.Count; stageIdx++)
            {
                StageData stage = _track.Stages[stageIdx];
                int nodesInRow = (stageIdx == 0) ? 1 : BranchCount;

                var row = new List<MapNode>();

                for (int pathIdx = 0; pathIdx < nodesInRow; pathIdx++)
                {
                    GameObject nodeObj = Instantiate(mapNodePrefab, nodeContainer);
                    MapNode node = nodeObj.GetComponent<MapNode>();

                    if (node == null)
                    {
                        Debug.LogError($"[MapScreen] mapNodePrefab is missing MapNode component.");
                        return;
                    }

                    node.Initialize(stageIdx, pathIdx, stage.Stage, stage.RequiredScore);
                    node.OnNodeClicked += OnNodeSelected;

                    RectTransform rt = nodeObj.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = CalculateNodePosition(stageIdx, pathIdx, nodesInRow);

                    row.Add(node);
                }

                _nodeGrid.Add(row);
            }

            DrawConnections();
        }

        private Vector2 CalculateNodePosition(int stageIdx, int pathIdx, int nodesInRow)
        {
            float totalWidth = (nodesInRow - 1) * columnSpacing;
            float startX = -totalWidth / 2f;
            float x = startX + pathIdx * columnSpacing;
            float y = verticalPadding + stageIdx * rowSpacing;

            return new Vector2(x, y);
        }

        private void ResizeContainer()
        {
            RectTransform rt = nodeContainer.GetComponent<RectTransform>();

            // Get actual viewport height at runtime
            RectTransform viewportRT = scrollRect.viewport != null
                ? scrollRect.viewport
                : scrollRect.GetComponent<RectTransform>();
            float viewportHeight = viewportRT.rect.height;

            float topNodeY = (_track.Stages.Count - 1) * rowSpacing;
            // Content must be topNodeY + viewportHeight so every stage can scroll into view
            float totalHeight = topNodeY + viewportHeight;
            float totalWidth = (BranchCount - 1) * columnSpacing + columnSpacing;
            rt.sizeDelta = new Vector2(totalWidth, totalHeight);

            Debug.Log($"[MapScreen] Viewport={viewportHeight}, Content={totalHeight}, TopNode={topNodeY}");
        }

        private void DrawConnections()
        {
            if (linePrefab == null) return;

            for (int stageIdx = 0; stageIdx < _nodeGrid.Count - 1; stageIdx++)
            {
                var currentRow = _nodeGrid[stageIdx];
                var nextRow = _nodeGrid[stageIdx + 1];

                if (stageIdx == 0)
                {
                    MapNode startNode = currentRow[0];
                    foreach (var nextNode in nextRow)
                    {
                        CreateLine(startNode, nextNode);
                    }
                }
                else
                {
                    for (int pathIdx = 0; pathIdx < currentRow.Count && pathIdx < nextRow.Count; pathIdx++)
                    {
                        CreateLine(currentRow[pathIdx], nextRow[pathIdx]);
                    }
                }
            }
        }

        private void CreateLine(MapNode from, MapNode to)
        {
            GameObject lineObj = Instantiate(linePrefab, nodeContainer);
            lineObj.transform.SetAsFirstSibling();

            RectTransform lineRT = lineObj.GetComponent<RectTransform>();
            lineRT.anchorMin = new Vector2(0.5f, 0f);
            lineRT.anchorMax = new Vector2(0.5f, 0f);
            Image lineImage = lineObj.GetComponent<Image>();

            if (lineImage != null)
                lineImage.color = lineColor;

            RectTransform fromRT = from.GetComponent<RectTransform>();
            RectTransform toRT = to.GetComponent<RectTransform>();

            Vector2 fromPos = fromRT.anchoredPosition;
            Vector2 toPos = toRT.anchoredPosition;
            Vector2 direction = toPos - fromPos;
            float distance = direction.magnitude;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            lineRT.anchoredPosition = (fromPos + toPos) / 2f;
            lineRT.sizeDelta = new Vector2(distance, lineWidth);
            lineRT.localRotation = Quaternion.Euler(0, 0, angle);
        }

        private void UpdateNodeStates()
        {
            int currentStage = _runState.CurrentStage;
            int chosenPath = -1;

            if (_runState.ChosenPath != null && _runState.ChosenPath.Length > 0)
                chosenPath = _runState.ChosenPath[0];

            for (int stageIdx = 0; stageIdx < _nodeGrid.Count; stageIdx++)
            {
                int stageNumber = stageIdx + 1;
                var row = _nodeGrid[stageIdx];

                for (int pathIdx = 0; pathIdx < row.Count; pathIdx++)
                {
                    MapNode node = row[pathIdx];

                    if (stageNumber < currentStage)
                    {
                        if (stageIdx == 0 || chosenPath == pathIdx)
                            node.SetState(MapNodeState.Completed);
                        else
                            node.SetState(MapNodeState.Locked);
                    }
                    else if (stageNumber == currentStage)
                    {
                        if (stageIdx == 0)
                        {
                            node.SetState(MapNodeState.Current);
                        }
                        else if (chosenPath < 0)
                        {
                            node.SetState(MapNodeState.Available);
                        }
                        else if (chosenPath == pathIdx)
                        {
                            node.SetState(MapNodeState.Current);
                        }
                        else
                        {
                            node.SetState(MapNodeState.Locked);
                        }
                    }
                    else
                    {
                        node.SetState(MapNodeState.Locked);
                    }
                }
            }
        }

        private void OnNodeSelected(MapNode node)
        {
            int stageNumber = node.StageIndex + 1;

            if (stageNumber != _runState.CurrentStage)
                return;

            if (node.StageIndex > 0 && (_runState.ChosenPath == null || _runState.ChosenPath.Length == 0))
            {
                _runState.ChosenPath = new int[] { node.PathIndex };
                RunStateManager.Save();
                UpdateNodeStates();
                Debug.Log($"[MapScreen] Path {node.PathIndex} selected.");
                return;
            }

            Debug.Log($"[MapScreen] Starting stage {stageNumber} on path {node.PathIndex}.");
            SceneManager.LoadScene(SceneNames.Run);
        }

        private void OnBack()
        {
            SceneManager.LoadScene(SceneNames.Main);
        }
    }
}
