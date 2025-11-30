using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Board
{
    public enum eMatchDirection
    {
        NONE,
        HORIZONTAL,
        VERTICAL,
        ALL
    }

    private int boardSizeX;

    private int boardSizeY;

    private int bottomBoardSizeX;

    private int bottomBoardSizeY;

    private Cell[,] m_cells;

    private Cell[,] m_bottomCells;

    private Transform m_root;

    private int m_matchMin;

    public Board(Transform transform, GameSettings gameSettings)
    {
        m_root = transform;

        m_matchMin = gameSettings.MatchesMin;

        this.boardSizeX = gameSettings.BoardSizeX;
        this.boardSizeY = gameSettings.BoardSizeY;

        this.bottomBoardSizeX = gameSettings.BottomBoardSizeX;
        this.bottomBoardSizeY = gameSettings.BottomBoardSizeY;

        m_cells = new Cell[boardSizeX, boardSizeY];
        m_bottomCells = new Cell[bottomBoardSizeX, bottomBoardSizeY];

        CreateBoard();
        CreateBottomBoard();
    }

    private void CreateBoard()
    {
        Vector3 origin = new Vector3(-boardSizeX * 0.5f + 0.5f, -boardSizeY * 0.5f + 0.5f, 0f);
        GameObject prefabBG = Resources.Load<GameObject>(Constants.PREFAB_CELL_BACKGROUND);
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                GameObject go = GameObject.Instantiate(prefabBG);
                go.transform.position = origin + new Vector3(x, y, 0f);
                go.transform.SetParent(m_root);

                Cell cell = go.GetComponent<Cell>();
                cell.Setup(x, y);

                m_cells[x, y] = cell;
            }
        }

        //set neighbours
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                if (y + 1 < boardSizeY) m_cells[x, y].NeighbourUp = m_cells[x, y + 1];
                if (x + 1 < boardSizeX) m_cells[x, y].NeighbourRight = m_cells[x + 1, y];
                if (y > 0) m_cells[x, y].NeighbourBottom = m_cells[x, y - 1];
                if (x > 0) m_cells[x, y].NeighbourLeft = m_cells[x - 1, y];
            }
        }

    }

    private void CreateBottomBoard()
    {
        Vector3 origin = new Vector3(-2.15f, -4.5f, 0);
        GameObject prefabBG = Resources.Load<GameObject>(Constants.PREFAB_CELL_BACKGROUND);
        for (int x = 0; x < bottomBoardSizeX; x++)
        {
            for (int y = 0; y < bottomBoardSizeY; y++)
            {
                GameObject go = GameObject.Instantiate(prefabBG);
                go.transform.position = origin + new Vector3(y, x, 0f);
                go.transform.SetParent(m_root);
                Cell cell = go.GetComponent<Cell>();
                cell.Setup(x, y);

                m_bottomCells[x, y] = cell;
                m_bottomCells[x, y].IsBottomBoardCell = true;
            }
        }
        //set neighbours
        for (int x = 0; x < bottomBoardSizeX; x++)
        {
            for (int y = 0; y < bottomBoardSizeY; y++)
            {
                if (y + 1 < bottomBoardSizeY) m_bottomCells[x, y].NeighbourUp = m_bottomCells[x, y + 1];
                if (x + 1 < bottomBoardSizeX) m_bottomCells[x, y].NeighbourRight = m_bottomCells[x + 1, y];
                if (y > 0) m_bottomCells[x, y].NeighbourBottom = m_bottomCells[x, y - 1];
                if (x > 0) m_bottomCells[x, y].NeighbourLeft = m_bottomCells[x - 1, y];
            }
        }
    }
    
    
    internal void Fill()
    {
        int totalCells = boardSizeX * boardSizeY;
        int numTypes = Enum.GetValues(typeof(NormalItem.eNormalType)).Length; // 7 - Types of Fish
    
        int units = totalCells / 3;
    
        int baseUnits = units / numTypes;
        int remainder = units % numTypes;
    
        int[] unitsPerType = new int[numTypes];
        for (int t = 0; t < numTypes; t++)
        {
            unitsPerType[t] = baseUnits + (t < remainder ? 1 : 0);
        }
    
        List<NormalItem.eNormalType> pool = new List<NormalItem.eNormalType>(totalCells);
        for (int t = 0; t < numTypes; t++)
        {
            int count = unitsPerType[t] * 3;
            for (int k = 0; k < count; k++) pool.Add((NormalItem.eNormalType)t);
        }
    
        // Shuffle pool (Fisher-Yates)
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }
    
        int idx = 0;
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                NormalItem item = new NormalItem();
                item.SetType(pool[idx++]);
                item.SetView();
                item.SetViewRoot(m_root);
    
                cell.Assign(item);
                cell.ApplyItemPosition(false);
            }
        }
    }

    internal void Shuffle()
    {
        List<Item> list = new List<Item>();
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                list.Add(m_cells[x, y].Item);
                m_cells[x, y].Free();
            }
        }

        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                int rnd = UnityEngine.Random.Range(0, list.Count);
                m_cells[x, y].Assign(list[rnd]);
                m_cells[x, y].ApplyItemMoveToPosition();

                list.RemoveAt(rnd);
            }
        }
    }
    
    public bool BoardIsClear()
    {
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                if (!cell.IsEmpty)
                {
                    return false;
                }
            }
        }
        return true;
    }


    internal void FillGapsWithNewItems()
    {
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                if (!cell.IsEmpty) continue;

                NormalItem item = new NormalItem();

                item.SetType(Utils.GetRandomNormalType());
                item.SetView();
                item.SetViewRoot(m_root);

                cell.Assign(item);
                cell.ApplyItemPosition(true);
            }
        }
    }

    internal void ExplodeAllItems()
    {
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                cell.ExplodeItem();
            }
        }
    }
    
    public void SortBottomBoard()
    {
        for (int x = 0; x < bottomBoardSizeX; x++)
        {
            for (int y = 0; y < bottomBoardSizeY; y++)
            {
                Cell cell = m_bottomCells[x, y];
                if (cell.IsEmpty) continue;
                
                int targetY = y;
                for (int j = y - 1; j >= 0; j--)
                {
                    if (m_bottomCells[x, j].IsEmpty)
                    {
                        targetY = j;
                    }
                    else
                    {
                        break;
                    }
                }

                Cell targetCell = m_bottomCells[x, targetY];
                Swap(cell, targetCell);
            }
        }
    }

    public void Swap(Cell cell1, Cell cell2, Action callback = null)
    {
        if (cell1.Item == null)
        {
            callback?.Invoke();
            return;
        }

        if (cell2 == null || cell2.Item == null) // If Cell 2 is empty
        {
            Item item = cell1.Item;
            cell1.Free(); // Clear Cell 1
            cell2.Assign(item); // Assign the item to Cell 2
            item.View.DOMove(cell2.transform.position, 0.3f).OnComplete(() => callback?.Invoke());
        }
        else
        {
            return;
        }
    }

    public void AutoMoveToWin()
    {
        Cell cell = null;
        if (BottomBoardIsClear())
        {
            MoveRandomCellToBottomBoard();
            cell = m_bottomCells[0, 0];
        }
        else
        {
            cell = m_bottomCells[0, 0];
            Cell targetCell = LookMatchesBoardCells(cell);
            
            if (targetCell != null)
            {
                Swap(targetCell, FirstEmptyBottomCell());
            }
        }
        CheckMatchesBottomBoard();
    }
    
    public void AutoMoveToLose()
    {
        Cell cell = null;
        if (!BottomBoardIsFull())
        {
            MoveRandomCellToBottomBoard();
            CheckMatchesBottomBoard();
        }
    }
    
    private void CheckMatchesBottomBoard()
    {
        for(int x = 0; x < bottomBoardSizeX; x++)
        {
            for(int y = 0; y < bottomBoardSizeY; y++)
            {
                Cell cell = m_bottomCells[x, y];
                if (cell.IsEmpty) continue;

                var horizontalMatches = GetHorizontalMatches(cell);
                if (horizontalMatches.Count >= m_matchMin)
                {
                    foreach (var matchCell in horizontalMatches)
                    {
                        matchCell.ExplodeItem();
                    }
                }

                var verticalMatches = GetVerticalMatches(cell);
                if (verticalMatches.Count >= m_matchMin)
                {
                    foreach (var matchCell in verticalMatches)
                    {
                        matchCell.ExplodeItem();
                    }
                }
            }
        }
        SortBottomBoard();
    }
    
    private Cell LookMatchesBoardCells(Cell cell)
    {
        for(int x = 0; x < boardSizeX; x++)
        {
            for(int y = 0; y < boardSizeY; y++)
            {
                Cell boardCell = m_cells[x, y];
                if (cell.IsSameType(boardCell))
                {
                    Debug.Log("Found matching cell on the main board for the bottom cell.");
                    return boardCell;
                }
            }
        }
        Debug.Log("No matching cells found on the main board for the bottom cell.");
        return null;
    }

    private void MoveRandomCellToBottomBoard()
    {
        List<Cell> filledCells = new List<Cell>();
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                if (!cell.IsEmpty)
                {
                    filledCells.Add(cell);
                }
            }
        }

        if (filledCells.Count == 0) return;

        int rndIndex = UnityEngine.Random.Range(0, filledCells.Count);
        Cell selectedCell = filledCells[rndIndex];

        Cell targetBottomCell = FirstEmptyBottomCell();
        if (targetBottomCell != null)
        {
            Swap(selectedCell, targetBottomCell);
        }
    }

    public List<Cell> GetHorizontalMatches(Cell cell)
    {
        List<Cell> list = new List<Cell>();
        list.Add(cell);

        //check horizontal match
        Cell newcell = cell;
        while (true)
        {
            Cell neib = newcell.NeighbourRight;
            if (neib == null) break;

            if (neib.IsSameType(cell))
            {
                list.Add(neib);
                newcell = neib;
            }
            else break;
        }

        newcell = cell;
        while (true)
        {
            Cell neib = newcell.NeighbourLeft;
            if (neib == null) break;

            if (neib.IsSameType(cell))
            {
                list.Add(neib);
                newcell = neib;
            }
            else break;
        }

        return list;
    }

    public Cell LookBottomsBoardCells(Cell cell)
    {
        if (BottomBoardIsFull()) return null;
        for(int i = 0; i < bottomBoardSizeX; i++)
        {
            for(int j = 0; j < bottomBoardSizeY; j++)
            {
                Cell bottomCell = m_bottomCells[i, j];
                if (cell.IsSameType(bottomCell))
                {
                    MoveAllCellsLeft(i, j + 1);
                    return m_bottomCells[i, j + 1];
                }
            }
        }
        return FirstEmptyBottomCell();
    }
    
    private Cell FirstEmptyBottomCell()
    {
        for(int x = 0; x < bottomBoardSizeX; x++)
        {
            for(int y = 0; y < bottomBoardSizeY; y++)
            {
                Cell cell = m_bottomCells[x, y];
                if (cell.IsEmpty)
                {
                    return cell;
                }
            }
        }
        return null;
    }
    
    private bool BottomBoardIsClear()
    {
        for (int x = 0; x < bottomBoardSizeX; x++)
        {
            for (int y = 0; y < bottomBoardSizeY; y++)
            {
                Cell cell = m_bottomCells[x, y];
                if (!cell.IsEmpty)
                {
                    return false;
                }
            }
        }
        return true;
    }
    
    private void MoveAllCellsLeft(int startX, int startY)
    {
        for(int x = bottomBoardSizeX - 1; x >= startX; x--)
        {
            for(int y = bottomBoardSizeY - 2; y >= startY; y--)
            {
                Swap(m_bottomCells[x, y], m_bottomCells[x, y + 1]);
            }
        }
    }

    public bool BottomBoardIsFull()
    {
        for (int x = 0; x < bottomBoardSizeX; x++)
        {
            for (int y = 0; y < bottomBoardSizeY; y++)
            {
                Cell cell = m_bottomCells[x, y];
                if (cell.IsEmpty)
                {
                    return false;
                }
            }
        }
        return true;
    }

    public List<Cell> GetVerticalMatches(Cell cell)
    {
        List<Cell> list = new List<Cell>();
        list.Add(cell);

        Cell newcell = cell;
        while (true)
        {
            Cell neib = newcell.NeighbourUp;
            if (neib == null) break;

            if (neib.IsSameType(cell))
            {
                list.Add(neib);
                newcell = neib;
            }
            else break;
        }

        newcell = cell;
        while (true)
        {
            Cell neib = newcell.NeighbourBottom;
            if (neib == null) break;

            if (neib.IsSameType(cell))
            {
                list.Add(neib);
                newcell = neib;
            }
            else break;
        }

        return list;
    }

    internal void ConvertNormalToBonus(List<Cell> matches, Cell cellToConvert)
    {
        eMatchDirection dir = GetMatchDirection(matches);

        BonusItem item = new BonusItem();
        switch (dir)
        {
            case eMatchDirection.ALL:
                item.SetType(BonusItem.eBonusType.ALL);
                break;
            case eMatchDirection.HORIZONTAL:
                item.SetType(BonusItem.eBonusType.HORIZONTAL);
                break;
            case eMatchDirection.VERTICAL:
                item.SetType(BonusItem.eBonusType.VERTICAL);
                break;
        }

        if (item != null)
        {
            if (cellToConvert == null)
            {
                int rnd = UnityEngine.Random.Range(0, matches.Count);
                cellToConvert = matches[rnd];
            }

            item.SetView();
            item.SetViewRoot(m_root);

            cellToConvert.Free();
            cellToConvert.Assign(item);
            cellToConvert.ApplyItemPosition(true);
        }
    }


    internal eMatchDirection GetMatchDirection(List<Cell> matches)
    {
        if (matches == null || matches.Count < m_matchMin) return eMatchDirection.NONE;

        var listH = matches.Where(x => x.BoardX == matches[0].BoardX).ToList();
        if (listH.Count == matches.Count)
        {
            return eMatchDirection.VERTICAL;
        }

        var listV = matches.Where(x => x.BoardY == matches[0].BoardY).ToList();
        if (listV.Count == matches.Count)
        {
            return eMatchDirection.HORIZONTAL;
        }

        if (matches.Count > 5)
        {
            return eMatchDirection.ALL;
        }

        return eMatchDirection.NONE;
    }

    internal List<Cell> FindFirstMatch()
    {
        List<Cell> list = new List<Cell>();

        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];

                var listhor = GetHorizontalMatches(cell);
                if (listhor.Count >= m_matchMin)
                {
                    list = listhor;
                    break;
                }

                var listvert = GetVerticalMatches(cell);
                if (listvert.Count >= m_matchMin)
                {
                    list = listvert;
                    break;
                }
            }
        }

        return list;
    }

    public List<Cell> CheckBonusIfCompatible(List<Cell> matches)
    {
        var dir = GetMatchDirection(matches);

        var bonus = matches.Where(x => x.Item is BonusItem).FirstOrDefault();
        if(bonus == null)
        {
            return matches;
        }

        List<Cell> result = new List<Cell>();
        switch (dir)
        {
            case eMatchDirection.HORIZONTAL:
                foreach (var cell in matches)
                {
                    BonusItem item = cell.Item as BonusItem;
                    if (item == null || item.ItemType == BonusItem.eBonusType.HORIZONTAL)
                    {
                        result.Add(cell);
                    }
                }
                break;
            case eMatchDirection.VERTICAL:
                foreach (var cell in matches)
                {
                    BonusItem item = cell.Item as BonusItem;
                    if (item == null || item.ItemType == BonusItem.eBonusType.VERTICAL)
                    {
                        result.Add(cell);
                    }
                }
                break;
            case eMatchDirection.ALL:
                foreach (var cell in matches)
                {
                    BonusItem item = cell.Item as BonusItem;
                    if (item == null || item.ItemType == BonusItem.eBonusType.ALL)
                    {
                        result.Add(cell);
                    }
                }
                break;
        }

        return result;
    }

    internal List<Cell> GetPotentialMatches()
    {
        List<Cell> result = new List<Cell>();
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];

                //check right
                /* example *\
                  * * * * *
                  * * * * *
                  * * * ? *
                  * & & * ?
                  * * * ? *
                \* example  */

                if (cell.NeighbourRight != null)
                {
                    result = GetPotentialMatch(cell, cell.NeighbourRight, cell.NeighbourRight.NeighbourRight);
                    if (result.Count > 0)
                    {
                        break;
                    }
                }

                //check up
                /* example *\
                  * ? * * *
                  ? * ? * *
                  * & * * *
                  * & * * *
                  * * * * *
                \* example  */
                if (cell.NeighbourUp != null)
                {
                    result = GetPotentialMatch(cell, cell.NeighbourUp, cell.NeighbourUp.NeighbourUp);
                    if (result.Count > 0)
                    {
                        break;
                    }
                }

                //check bottom
                /* example *\
                  * * * * *
                  * & * * *
                  * & * * *
                  ? * ? * *
                  * ? * * *
                \* example  */
                if (cell.NeighbourBottom != null)
                {
                    result = GetPotentialMatch(cell, cell.NeighbourBottom, cell.NeighbourBottom.NeighbourBottom);
                    if (result.Count > 0)
                    {
                        break;
                    }
                }

                //check left
                /* example *\
                  * * * * *
                  * * * * *
                  * ? * * *
                  ? * & & *
                  * ? * * *
                \* example  */
                if (cell.NeighbourLeft != null)
                {
                    result = GetPotentialMatch(cell, cell.NeighbourLeft, cell.NeighbourLeft.NeighbourLeft);
                    if (result.Count > 0)
                    {
                        break;
                    }
                }

                /* example *\
                  * * * * *
                  * * * * *
                  * * ? * *
                  * & * & *
                  * * ? * *
                \* example  */
                Cell neib = cell.NeighbourRight;
                if (neib != null && neib.NeighbourRight != null && neib.NeighbourRight.IsSameType(cell))
                {
                    Cell second = LookForTheSecondCellVertical(neib, cell);
                    if (second != null)
                    {
                        result.Add(cell);
                        result.Add(neib.NeighbourRight);
                        result.Add(second);
                        break;
                    }
                }

                /* example *\
                  * * * * *
                  * & * * *
                  ? * ? * *
                  * & * * *
                  * * * * *
                \* example  */
                neib = null;
                neib = cell.NeighbourUp;
                if (neib != null && neib.NeighbourUp != null && neib.NeighbourUp.IsSameType(cell))
                {
                    Cell second = LookForTheSecondCellHorizontal(neib, cell);
                    if (second != null)
                    {
                        result.Add(cell);
                        result.Add(neib.NeighbourUp);
                        result.Add(second);
                        break;
                    }
                }
            }

            if (result.Count > 0) break;
        }

        return result;
    }

    private List<Cell> GetPotentialMatch(Cell cell, Cell neighbour, Cell target)
    {
        List<Cell> result = new List<Cell>();

        if (neighbour != null && neighbour.IsSameType(cell))
        {
            Cell third = LookForTheThirdCell(target, neighbour);
            if (third != null)
            {
                result.Add(cell);
                result.Add(neighbour);
                result.Add(third);
            }
        }

        return result;
    }

    private Cell LookForTheSecondCellHorizontal(Cell target, Cell main)
    {
        if (target == null) return null;
        if (target.IsSameType(main)) return null;

        //look right
        Cell second = null;
        second = target.NeighbourRight;
        if (second != null && second.IsSameType(main))
        {
            return second;
        }

        //look left
        second = null;
        second = target.NeighbourLeft;
        if (second != null && second.IsSameType(main))
        {
            return second;
        }

        return null;
    }

    private Cell LookForTheSecondCellVertical(Cell target, Cell main)
    {
        if (target == null) return null;
        if (target.IsSameType(main)) return null;

        //look up        
        Cell second = target.NeighbourUp;
        if (second != null && second.IsSameType(main))
        {
            return second;
        }

        //look bottom
        second = null;
        second = target.NeighbourBottom;
        if (second != null && second.IsSameType(main))
        {
            return second;
        }

        return null;
    }

    private Cell LookForTheThirdCell(Cell target, Cell main)
    {
        if (target == null) return null;
        if (target.IsSameType(main)) return null;

        //look up
        Cell third = CheckThirdCell(target.NeighbourUp, main);
        if (third != null)
        {
            return third;
        }

        //look right
        third = null;
        third = CheckThirdCell(target.NeighbourRight, main);
        if (third != null)
        {
            return third;
        }

        //look bottom
        third = null;
        third = CheckThirdCell(target.NeighbourBottom, main);
        if (third != null)
        {
            return third;
        }

        //look left
        third = null;
        third = CheckThirdCell(target.NeighbourLeft, main); ;
        if (third != null)
        {
            return third;
        }

        return null;
    }

    private Cell CheckThirdCell(Cell target, Cell main)
    {
        if (target != null && target != main && target.IsSameType(main))
        {
            return target;
        }

        return null;
    }

    internal void ShiftDownItems()
    {
        for (int x = 0; x < boardSizeX; x++)
        {
            int shifts = 0;
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                if (cell.IsEmpty)
                {
                    shifts++;
                    continue;
                }

                if (shifts == 0) continue;

                Cell holder = m_cells[x, y - shifts];

                Item item = cell.Item;
                cell.Free();

                holder.Assign(item);
                item.View.DOMove(holder.transform.position, 0.3f);
            }
        }
    }

    public void Clear()
    {
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                cell.Clear();

                GameObject.Destroy(cell.gameObject);
                m_cells[x, y] = null;
            }
        }
    }
}
