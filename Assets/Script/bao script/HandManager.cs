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

    public GameObject costbar;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rollCost.text = "Cost: " + costStart.ToString();

    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void rand_n_addUnit()
    {

        if (Time.timeScale <= 0) 
        {
            return;
        }
        // If have 5 unit in hand return
        if (unitList.Count > 4)
        {
            return;
        }
        // if not enough coin then return
        if (!gameManager.TrySpendCoins(costStart))
        {
            return;
        }
        int randomIndex = Random.Range(0, unitPack.unit_list.Count);
        UnitData curr = unitPack.unit_list[randomIndex];

        unitList.Add(curr);
        costStart += Mathf.RoundToInt(Mathf.Pow(((costStart * 5) / 100), 2));
        rollCost.text = "Cost: " + costStart.ToString();
        updInv();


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
