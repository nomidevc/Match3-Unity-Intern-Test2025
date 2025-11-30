using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BoardController : MonoBehaviour
{
    public event Action OnMoveEvent = delegate { };

    public bool IsBusy { get; private set; }
    
    public bool IsTimerMode { get; private set; }
    
    public bool IsAutoPlayToWin { get; set; }
    
    public bool IsAutoPlayToLose { get; set; }

    private Board m_board;

    private GameManager m_gameManager;

    private Camera m_cam;

    private Collider2D m_hitCollider;

    private GameSettings m_gameSettings;

    private List<Cell> m_potentialMatch;

    private float m_timeAfterFill;

    private bool m_hintIsShown;

    private bool m_gameOver;
    
    private bool m_gameWin;
    

    public void StartGame(GameManager gameManager, GameSettings gameSettings)
    {
        m_gameManager = gameManager;

        m_gameSettings = gameSettings;

        m_gameManager.StateChangedAction += OnGameStateChange;

        m_cam = Camera.main;

        m_board = new Board(this.transform, gameSettings);

        Fill();
    }

    private void Fill()
    {
        m_board.Fill();
        //FindMatchesAndCollapse();
    }

    private void OnGameStateChange(GameManager.eStateGame state)
    {
        switch (state)
        {
            case GameManager.eStateGame.GAME_STARTED:
                IsBusy = false;
                break;
            case GameManager.eStateGame.PAUSE:
                IsBusy = true;
                break;
            case GameManager.eStateGame.GAME_OVER:
                m_gameOver = true;
                //StopHints();
                break;
        }
    }


    public void Update()
    {
        if (m_gameOver) return;
        if (IsBusy) return;
        
        if (Input.GetMouseButtonDown(0) && !IsAutoPlayToWin && !IsAutoPlayToLose)
        {
            Vector2 worldPoint = m_cam.ScreenToWorldPoint(Input.mousePosition);
            Collider2D hitCol = Physics2D.OverlapPoint(worldPoint);
            if (hitCol != null)
            {
                Debug.Log("Hit " + hitCol.name);
                m_hitCollider = hitCol;
                
                Cell c1 = m_hitCollider.GetComponent<Cell>();
                if (!c1.IsBottomBoardCell)
                {
                    Cell c2 = m_board.LookBottomsBoardCells(c1);
                    if (c1 != null && c2 != null)
                    {
                        IsBusy = true;
                        m_board.Swap(c1, c2, () =>
                        { 
                            FindMatchesAndCollapse(c1, c2);
                        });
                        c2.OldCellPosition = c1;
                        m_board.SortBottomBoard();
                        IsBusy = false;
                        ResetRayCast();
                    }
                }
                else if (IsTimerMode)
                {
                    Debug.Log("Tapped bottom cell " + c1.name);
                    Cell oldCellPos = c1.OldCellPosition;
                    if (oldCellPos != null)
                    {
                        IsBusy = true;
                        m_board.Swap(c1, oldCellPos, () =>
                        {
                            FindMatchesAndCollapse(c1, oldCellPos);
                        });
                        m_board.SortBottomBoard();
                        IsBusy = false;
                        ResetRayCast();
                    }
                }
            }
            else
            { 
                ResetRayCast();
            }
        }

        if (Input.GetMouseButtonUp(0))
        {
            IsBusy = false;
            ResetRayCast();
        }
    }

    private void ResetRayCast()
    {
        m_hitCollider = null;
    }

    private void FindMatchesAndCollapse(Cell cell1, Cell cell2)
    {
            List<Cell> cells1 = GetMatches(cell1);
            List<Cell> cells2 = GetMatches(cell2);

            List<Cell> matches = new List<Cell>();
            matches.AddRange(cells1);
            matches.AddRange(cells2);
            matches = matches.Distinct().ToList();

            if (matches.Count < m_gameSettings.MatchesMin)
            {
                m_board.Swap(cell1, cell2, () =>
                {
                    IsBusy = false;
                });
            }
            else
            {
                OnMoveEvent();

                CollapseMatches(matches, cell2);
                
            }
            CheckIfGameOver();
            CheckIfGameWin();
        
    }

    private void FindMatchesAndCollapse()
    {
        List<Cell> matches = m_board.FindFirstMatch();

        if (matches.Count > 0)
        {
            CollapseMatches(matches, null);
        }
        else
        {
            m_potentialMatch = m_board.GetPotentialMatches();
            if (m_potentialMatch.Count > 0)
            {
                IsBusy = false;

                m_timeAfterFill = 0f;
            }
            else
            {
                //StartCoroutine(RefillBoardCoroutine());
                //StartCoroutine(ShuffleBoardCoroutine());
            }
        }
    }

    private List<Cell> GetMatches(Cell cell)
    {
        List<Cell> listHor = m_board.GetHorizontalMatches(cell);
        if (listHor.Count < m_gameSettings.MatchesMin)
        {
            listHor.Clear();
        }

        List<Cell> listVert = m_board.GetVerticalMatches(cell);
        if (listVert.Count < m_gameSettings.MatchesMin)
        {
            listVert.Clear();
        }

        return listHor.Concat(listVert).Distinct().ToList();
    }

    private void CollapseMatches(List<Cell> matches, Cell cellEnd)
    {
        for (int i = 0; i < matches.Count; i++)
        {
            matches[i].ExplodeItem();
        }

        if(matches.Count > m_gameSettings.MatchesMin)
        {
            //m_board.ConvertNormalToBonus(matches, cellEnd);
        }

        //StartCoroutine(ShiftDownItemsCoroutine());
    }

    public void EnableTappedBottomCells()
    {
        IsTimerMode = true;
    }

    public void PerformAutoPlay()
    {
        if (IsAutoPlayToWin)
        {
            StartCoroutine(PerformAutoPlayToWin());
        }
        if (IsAutoPlayToLose)
        {
            StartCoroutine(PerformAutoPlayToLose());
        }
    }
    
    public IEnumerator PerformAutoPlayToWin()
    {
        while (!m_gameWin)
        {
            if (IsBusy)
            {
                yield return null; 
                continue;
            }

            IsBusy = true; 
            m_board.AutoMoveToWin();
            CheckIfGameWin();
            IsBusy = false; // 

            yield return new WaitForSeconds(0.5f);
        }
    }
    
    public IEnumerator PerformAutoPlayToLose()
    {
        while (!m_gameOver)
        {
            if (IsBusy)
            {
                yield return null;
                continue;
            }

            IsBusy = true; 
            m_board.AutoMoveToLose();
            CheckIfGameOver();
            IsBusy = false; 

            yield return new WaitForSeconds(0.5f);
        }
    }

    private IEnumerator ShiftDownItemsCoroutine()
    {
        m_board.ShiftDownItems();   

        yield return new WaitForSeconds(0.2f);

        m_board.FillGapsWithNewItems();

        yield return new WaitForSeconds(0.2f);

        FindMatchesAndCollapse();
    }

    private IEnumerator RefillBoardCoroutine()
    {
        m_board.ExplodeAllItems();

        yield return new WaitForSeconds(0.2f);

        m_board.Fill();

        yield return new WaitForSeconds(0.2f);

        FindMatchesAndCollapse();
    }

    private IEnumerator ShuffleBoardCoroutine()
    {
        m_board.Shuffle();

        yield return new WaitForSeconds(0.3f);

        FindMatchesAndCollapse();
    }


    private void SetSortingLayer(Cell cell1, Cell cell2)
    {
        if (cell1.Item != null) cell1.Item.SetSortingLayerHigher();
        if (cell2.Item != null) cell2.Item.SetSortingLayerLower();
    }

    private bool AreItemsNeighbor(Cell cell1, Cell cell2)
    {
        return cell1.IsNeighbour(cell2);
    }

    internal void Clear()
    {
        m_board.Clear();
    }

    private void ShowHint()
    {
        m_hintIsShown = true;
        foreach (var cell in m_potentialMatch)
        {
            cell.AnimateItemForHint();
        }
    }

    private void StopHints()
    {
        m_hintIsShown = false;
        foreach (var cell in m_potentialMatch)
        {
            cell.StopHintAnimation();
        }

        m_potentialMatch.Clear();
    }
    
    
    private void CheckIfGameOver()
    {
        if (IsTimerMode)
        {
            return;
        }
        if (m_board.BottomBoardIsFull() && !m_gameOver)
        {
            m_gameOver = true;
            m_gameManager.GameOver();
        }
    }
    
    private void CheckIfGameWin()
    {
        if (m_board.BoardIsClear() && !m_gameWin)
        {
            m_gameWin = true;
            m_gameManager.GameWin();
        }
    }
    
    
}
