using System.Collections.Generic;
using System.Text;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
public class HandManager : MonoBehaviour
{
    public List<UnitData> unitList = new List<UnitData>();
    public UnitList unitPack;

    public InputManager inputManager;
    public GameManager gameManager;
    public GameObject Hotbar;
    public TMP_Text rollCost;

    public Transform cardPreview;


    public Transform cardbar;
    public int costStart = 50;
    public int rollCostAdd = 10;       // added (Jal): flat increase per roll
    public int rollCostPercent = 10;   // added (Jal): plus this % of the current cost

    [Header("Roll odds (added by Jal)")]
    public WaveSpawner waveSpawner;                          // left empty = found automatically
    public int earlyUntil = 5;                               // waves 1-5 = early
    public int midUntil = 12;                                // waves 6-12 = middle, 13+ = late
    // chance for tier 1 / 2 / 3 (x = common, y = middle, z = rare)
    public Vector3 earlyOdds = new Vector3(70, 25, 5);
    public Vector3 midOdds   = new Vector3(30, 55, 15);
    public Vector3 lateOdds  = new Vector3(15, 40, 45);

    public GameObject costbar;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rollCost.text = "COST: " + costStart.ToString();
        if (waveSpawner == null) waveSpawner = FindAnyObjectByType<WaveSpawner>();

    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public bool rand_n_addUnit()
    {

        if (Time.timeScale <= 0) 
        {
            return false;
        }
        // If have 5 unit in hand return
        if (unitList.Count > 4)
        {
            return false;
        }
        // if not enough coin then return
        if (!gameManager.TrySpendCoins(costStart))
        {
            return false;
        }
        UnitData curr = rollUnit();   // changed (Jal): odds depend on the wave

        unitList.Add(curr);
        costStart += rollCostAdd + costStart * rollCostPercent / 100;   // changed (Jal): 50, 65, 81, 99, 118... instead of exploding
        rollCost.text = "COST: " + costStart.ToString();
        updInv();

        return true;
    }
    
    // Picks a tier by wave odds, then a random unit inside that tier (added by Jal)
    UnitData rollUnit()
    {
        List<UnitData> pool = unitPack.unit_list;
        int wave = waveSpawner != null ? Mathf.Max(1, waveSpawner.currentWave) : 1;
        Vector3 odds = wave <= earlyUntil ? earlyOdds : wave <= midUntil ? midOdds : lateOdds;

        // how many units are in each tier, so a tier's chance is split evenly between them
        int[] count = new int[4];
        foreach (UnitData u in pool) count[Mathf.Clamp(u.tier, 1, 3)]++;

        float[] w = new float[pool.Count];
        float total = 0f;
        for (int i = 0; i < pool.Count; i++)
        {
            int t = Mathf.Clamp(pool[i].tier, 1, 3);
            w[i] = odds[t - 1] / count[t];
            total += w[i];
        }
        if (total <= 0f) return pool[Random.Range(0, pool.Count)];   // odds all zero: plain random

        float pick = Random.Range(0f, total);
        for (int i = 0; i < pool.Count; i++)
        {
            pick -= w[i];
            if (pick < 0f) return pool[i];
        }
        return pool[pool.Count - 1];
    }


    public void updInv()
    {
        int count = 0;
        foreach (UnitData ud in unitList)
        {

            if (ud != null)
            {
                //Hotbar.transform.GetChild(count).GetChild(0).GetComponent<TMP_Text>().text = ud.name;
                //costbar.transform.GetChild(count).GetComponent<TMP_Text>().text = ud.cost.ToString();
                cardbar.GetChild(count).GetChild(1).GetChild(0).GetComponent<TMP_Text>().text = ud.name;
                cardbar.GetChild(count).GetChild(2).GetChild(0).GetComponent<TMP_Text>().text = ud.cost.ToString();

                GameObject obj = Instantiate(ud.unitModel, cardPreview.GetChild(count).GetChild(1).position, Quaternion.identity);
                obj.layer = 7;
                obj.transform.parent = cardPreview.GetChild(count).GetChild(1);
            }
            count += 1;
        }

        inputManager.updList();
    }

    public void removeInvUnit(int index)
    {
        unitList.RemoveAt(index);
        print(unitList.Count);
        clearInv();
        updInv();
    }

    public void clearInv()
    {

        foreach (Transform t in cardbar) 
        {
            t.GetChild(1).GetChild(0).GetComponent<TMP_Text>().text = "";
            t.GetChild(2).GetChild(0).GetComponent<TMP_Text>().text = "";
        }
        foreach (Transform t in cardPreview) 
        {
            foreach (Transform tr in t.GetChild(1)) 
            {
                Destroy(tr.gameObject);
            }
        }
        
    }
}
