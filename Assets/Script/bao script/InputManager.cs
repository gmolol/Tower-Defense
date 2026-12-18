using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
public class InputManager : MonoBehaviour
{
    [Header("Movement(Cam)")]
    public InputAction inp;
    public Vector3 move;
    private float speed = 0.2f;



    [Header("Map Generator")]
    public PathGenerator pathGenerator;

    [Header("Camera")]
    public Camera cam;
    private float zoom;
    private float velocity = 0.5f;
    Vector3 tarPos;
    public float pitch, yaw, targetYaw, yawVel;
    bool centeredOnPath = false;    // camera jumps to the path once at the start (added by Gmo)
    public float mapMargin = 2f;    // extra space shown around the map edges (added by Gmo)
    public float rotateSpeed = 90f;     // Q/E turn speed in degrees per second (added by Gmo)
    public float rotateSmooth = 0.1f;   // how long the turn takes to catch up (smaller = snappier) (added by Gmo)
    public float moveSmooth = 0.25f;    // how long panning takes to catch up (added by Gmo)
    Vector3 focusPos;                   // the spot on the ground in the middle of the screen (added by Gmo)
    Vector3 smoothFocus;                // where that spot is right now while gliding (added by Gmo)
    Vector3 focusVel;

    [Header("Hand Manager")]
    public HandManager handManager;
    [Header("Deck Manager")]
    public DeckManager deckManager;

    [Header("Unit List")]
    public UnitList unitObject;
    List<UnitData> unitList;


    [Header("Display")]
    public GameObject display;
    GameObject statDisplay;
    GameObject unitDisplay;
    GameObject nameDisplay;
    GameObject typeDisplay;
    public GameObject previewArea;
    GameObject prevUnit;
    public int lastPress = -1;

    public Transform cardBar;

    [Header("Unit")]
    // keyboard stuff
    public Material rangeMat;
    Key[] digits =
    {
        Key.Digit1, Key.Digit2, Key.Digit3,
        Key.Digit4, Key.Digit5, Key.Digit6,
        Key.Digit7, Key.Digit8, Key.Digit9

    };
    
    int currentUnit = DESELECTED;
    GameObject phantom;
    GameObject lastSelected;
    GameObject currRange;

    public GameObject SelectedTower =>  lastSelected;       // players choice on what upgrade/target buttons they clicked


    public LayerMask hitMask;
    [Header("Constant")]
    const int DESELECTED = -1;

    [Header("Champion follow")]       // added (Jal)
    public Transform follow;          // set by ChampionSpawner; the camera follows this
    public bool following = true;     // F toggles between following the champion and the free camera
    public float followZoom = 8f;     // zoom used when the champion first appears (smaller = closer)
    Transform followed;               // remembers which champion we already zoomed in on

    [Header("Intro shot")]            // added (Gmo)
    public bool playIntro = true;     // start on the champion, pull out to show the whole map, then come back
    public float introHoldChampion = 1f;   // seconds on the champion at the start
    public float introZoomTime = 1.5f;     // seconds to zoom out (and back in)
    public float introHoldMap = 2f;        // seconds showing the whole map
    float introTime = -1f;            // -1 = no intro running


    [Header("Range circle & placement")]   // added (Jal)
    public float rangeLift = 0.2f;                                     // circle floats this far above the tower's feet (clears the road)
    public Color rangeOkColor = new Color(0.7f, 0.4f, 1f, 0.3f);       // purple = you can place here
    public Color rangeBadColor = new Color(1f, 0.25f, 0.25f, 0.3f);    // red = you can't
    public float minTowerGap = 1f;                                     // towers can't be placed closer than this

    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        inp.Enable();
        zoom = cam.orthographicSize;
        tarPos = cam.transform.position;

        Vector3 e = cam.transform.eulerAngles;
        pitch = e.x;
        yaw = targetYaw = e.y;

        // the camera orbits around the spot it looks at, not around itself (added by Gmo)
        focusPos = tarPos + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * getLookAhead();
        smoothFocus = focusPos;

        unitList = handManager.unitList;


        initializeDisplay();
    }

    
    void Update()
    {

        // ===================================
        // check if click on unit
        // ===================================
        if (Mouse.current.leftButton.wasPressedThisFrame) 
        {
            isUnit();
        }

        // ===================================
        //          CAM CONTROL
        // ===================================
        Vector2 scroll = Mouse.current.scroll.ReadValue();
        if (scroll.y > 0)
        {
            zoom -= 1;
        }
        else if (scroll.y < 0)
        {
            zoom += 1;
        }
        //print(scroll);

        // added (Jal): F switches between following the champion and the free camera
        if (follow != null && Keyboard.current.fKey.wasPressedThisFrame) following = !following;
        bool followChampion = follow != null && following;

        zoom = Mathf.Clamp(zoom, 4f, getMaxZoom());     // can't zoom out past the map (added by Gmo)
        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, zoom, ref velocity, 0.25f);
        //move = inp.ReadValue<Vector3>().normalized;

        // changed (Gmo): turn by degrees per SECOND instead of per frame, so it is the same speed on any PC
        // unscaled time = the camera still turns normally at x2 game speed
        float dt = Time.unscaledDeltaTime;
        if (Keyboard.current.qKey.isPressed) 
        {
            targetYaw += rotateSpeed * dt;
        }
        if (Keyboard.current.eKey.isPressed)
        {
            targetYaw -= rotateSpeed * dt;
        }
        yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawVel, rotateSmooth, Mathf.Infinity, dt);

        Vector3 raw = inp.ReadValue<Vector3>();
        Vector3 move = Quaternion.Euler(0f, yaw, 0f) * raw;


        if (!followChampion) focusPos += move.normalized * speed;   // changed (Jal): WASD pans only in free camera; otherwise it moves the champion

        // ===================================
        //  KEEP THE VIEW ON THE MAP (added by Gmo)
        // ===================================
        // the camera is tilted, so it looks at a spot IN FRONT of itself ("focus").
        // we move/clamp that focus point, then put the camera back behind it.
        // changed (Gmo): the focus is remembered between frames, so Q/E spins AROUND it
        // (like walking around a table) instead of the camera turning its head in place
        float lookAhead = getLookAhead();
        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 focus = focusPos;

        if (followChampion) focus = follow.position;    // added (Jal): look at the champion

        // first frame the path exists: aim at the middle of the path
        bool snap = false;
        if (!centeredOnPath && pathGenerator != null && pathGenerator.path.Count > 1)
        {
            focus = getPathCenter();
            centeredOnPath = true;
            snap = true;

            // start fully zoomed out so the whole map (start AND end of the path) is visible
            zoom = getMaxZoom();
            cam.orthographicSize = zoom;
        }

        focus = clampFocusToMap(focus);
        focusPos = focus;
        tarPos = new Vector3(focus.x, tarPos.y, focus.z) - forward * lookAhead;

        if (snap) smoothFocus = focusPos;      // jump there at the start instead of gliding

        // added (Jal): when the champion first appears, zoom in so the camera can follow it
        // (fully zoomed out, the whole map fits on screen and the camera has nowhere to move)
        // moved (Gmo): this runs AFTER the start-of-game zoom-out above. The champion and the road
        // appear on the same frame, so before, the zoom-out could undo this zoom-in depending on
        // which script Unity happened to run first
        if (follow != null && follow != followed)
        {
            followed = follow;
            zoom = Mathf.Min(zoom, followZoom);

            // added (Gmo): start the intro shot right on the champion
            if (playIntro)
            {
                introTime = 0f;
                following = true;
            }
        }

        if (introTime >= 0f) runIntro();

        // ===================================
        //  PLACING UNIT
        // ===================================

        isNumKeyPressed();
        if (phantom)
        {
            phantomToMouse();
        }

        if (Mouse.current.leftButton.wasPressedThisFrame && currentUnit != DESELECTED)
        {
            print(currentUnit);
            rayCastandPlace(currentUnit);
        }
    }

    // ============================================
    //      INTRO SHOT (added by Gmo)
    // ============================================
    // 1. hold on the champion   2. zoom out to the whole map (spawn to rift)
    // 3. hold on the map        4. zoom back into the champion
    // Any key, click or scroll skips it. Runs on real time, so x2 and pauses don't affect it.
    void runIntro()
    {
        // the player did something: stop the intro and glide back to the champion normally
        bool skip = Keyboard.current.anyKey.wasPressedThisFrame
                 || Mouse.current.leftButton.wasPressedThisFrame
                 || Mouse.current.rightButton.wasPressedThisFrame
                 || Mouse.current.scroll.ReadValue().y != 0f;
        if (skip || follow == null) { endIntro(); return; }

        introTime += Time.unscaledDeltaTime;

        float t1 = introHoldChampion;          // end of the first hold
        float t2 = t1 + introZoomTime;         // fully zoomed out
        float t3 = t2 + introHoldMap;          // end of the map hold
        float t4 = t3 + introZoomTime;         // back on the champion

        // how far out we are: 0 = on the champion, 1 = whole map
        float p;
        if (introTime < t1) p = 0f;
        else if (introTime < t2) p = (introTime - t1) / introZoomTime;
        else if (introTime < t3) p = 1f;
        else if (introTime < t4) p = 1f - (introTime - t3) / introZoomTime;
        else { endIntro(); return; }

        p = p * p * (3f - 2f * p);             // smooth start and stop (no sudden jerks)

        // zoom and aim at the same time, from the champion to the middle of the road
        zoom = Mathf.Lerp(followZoom, getMaxZoom(), p);
        cam.orthographicSize = zoom;
        velocity = 0f;

        Vector3 f = Vector3.Lerp(follow.position, getPathCenter(), p);
        focusPos = clampFocusToMap(f);
        smoothFocus = focusPos;                // place the camera exactly, no gliding
        focusVel = Vector3.zero;
    }

    void endIntro()
    {
        introTime = -1f;
        zoom = followZoom;                     // the normal camera glides back to the champion from here
    }

    // ============================================
    //      CAMERA HELPERS (added by Gmo)
    // ============================================

    // edges of the play area. falls back to Bao's original -24..24 box if there's no map
    Bounds getMapBounds()
    {
        if (pathGenerator != null && pathGenerator.map != null)
        {
            Renderer r = pathGenerator.map.GetComponent<Renderer>();
            if (r != null) return r.bounds;
        }
        return new Bounds(Vector3.zero, new Vector3(48f, 0f, 48f));
    }

    // how far in front of the camera (along the ground) the center of the screen is
    // straight down (90) = 0, tilted 45 = as far ahead as the camera is high
    float getLookAhead()
    {
        float height = tarPos.y - getMapBounds().max.y;
        return height / Mathf.Tan(pitch * Mathf.Deg2Rad);
    }

    // how much ground the screen shows from its center to its edge
    //   wide = left/right,  deep = toward/away from the camera
    // tilting stretches the "deep" direction across the ground (divide by sin)
    void getHalfView(float size, out float wide, out float deep)
    {
        wide = size * cam.aspect;
        deep = size / Mathf.Sin(pitch * Mathf.Deg2Rad);
    }

    // keeps the WHOLE screen on the map (plus a small margin), not just its center
    Vector3 clampFocusToMap(Vector3 focus)
    {
        if (!cam.orthographic) return focus;

        Bounds map = getMapBounds();
        map.Expand(new Vector3(mapMargin * 2f, 0f, mapMargin * 2f));   // allow a small border around the map
        getHalfView(cam.orthographicSize, out float wide, out float deep);

        // when rotated with Q/E, the screen rectangle turns on the map
        float c = Mathf.Abs(Mathf.Cos(yaw * Mathf.Deg2Rad));
        float s = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad));
        float halfX = c * wide + s * deep;
        float halfZ = s * wide + c * deep;

        focus.x = clampInside(focus.x, map.min.x, map.max.x, halfX);
        focus.z = clampInside(focus.z, map.min.z, map.max.z, halfZ);
        return focus;
    }

    // clamp so [value - half, value + half] stays inside [min, max]
    // if the view is bigger than the map, just stay in the middle
    float clampInside(float value, float min, float max, float half)
    {
        if (max - min <= half * 2f) return (min + max) / 2f;
        return Mathf.Clamp(value, min + half, max - half);
    }

    // zoom where the WHOLE map (plus margin) fits on screen, so nothing is cut off.
    // both directions must fit, so use the bigger of the two
    float getMaxZoom()
    {
        if (!cam.orthographic) return 17.4f;

        Bounds map = getMapBounds();
        float fitWide = (map.extents.x + mapMargin) / cam.aspect;
        float fitDeep = (map.extents.z + mapMargin) * Mathf.Sin(pitch * Mathf.Deg2Rad);
        return Mathf.Max(4f, fitWide, fitDeep);
    }

    // middle of the generated path (box around every path point)
    Vector3 getPathCenter()
    {
        List<Vector3> points = pathGenerator.GetWorldPath();
        Bounds box = new Bounds(points[0], Vector3.zero);
        foreach (Vector3 p in points)
        {
            box.Encapsulate(p);
        }
        return box.center;
    }

    private void LateUpdate()
    {
        // changed (Gmo): glide the FOCUS, then place the camera behind it at the current angle.
        // before, the camera position glided on its own and lagged behind the turn,
        // so the middle of the screen slid sideways every time you pressed Q/E
        float dt = Time.unscaledDeltaTime;
        smoothFocus = Vector3.SmoothDamp(smoothFocus, focusPos, ref focusVel, moveSmooth, Mathf.Infinity, dt);

        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 camPos = smoothFocus - forward * getLookAhead();
        camPos.y = tarPos.y;

        // added (Gmo): the screen shake from CamShake, on top of the normal position
        // (rotated so "right" and "up" mean right and up on the screen)
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        if (CamShake.Instance != null) camPos += rot * CamShake.Instance.offset;

        cam.transform.position = camPos;
        cam.transform.rotation = rot;
    }


    // ===================================
    //      CLICK ON UNIT
    // ===================================

    bool isUnit() 
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return true;
        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit) )
        {
            
            if (hit.collider.gameObject.CompareTag("Towers"))
            {
                GameObject currentSelected = hit.collider.gameObject;

                //if (currentSelected = lastSelected) return true;
                display.SetActive(true);


                clearSelect();
                var script = hit.collider.gameObject.GetComponent<UnitStat>();
                var (unitName, dmg, spa, rng, plc, type) = script.getStat();

                GameObject unim;
                unim = Instantiate(hit.collider.gameObject, previewArea.transform.position,Quaternion.identity);
                unim.layer = 7;
                unim.transform.parent = previewArea.transform;
                prevUnit = unim;

                nameDisplay.GetComponent<TMP_Text>().text = unitName;
                statDisplay.transform.GetChild(0).GetComponent<TMP_Text>().text = $"DMG: {dmg}";
                statDisplay.transform.GetChild(1).GetComponent<TMP_Text>().text = $"SPA: {spa}";
                statDisplay.transform.GetChild(2).GetComponent<TMP_Text>().text = $"RNG: {rng}";
                statDisplay.transform.GetChild(3).transform.GetChild(0).GetComponent<TMP_Text>().text = type;
                
                currRange = hit.collider.gameObject.transform.GetChild(0).gameObject;

                if (lastSelected && lastSelected != currentSelected) 
                {
                    lastSelected.transform.GetChild(0).gameObject.SetActive(false);
                    Destroy(previewArea.transform.GetChild(0).gameObject);
                }

                currRange.SetActive(true);
                lastSelected = hit.collider.gameObject;
                return true;
            }
        }



        clearSelect();
        display.SetActive(false);
        return false;
    }
    void clearSelect() 
    {
        if (currRange) { currRange.SetActive(false); }
        if (prevUnit) { Destroy(prevUnit); }
        currRange = null;
        prevUnit = null;
        lastSelected = null;
        
    }


    // ===================================
    //      Display Helper
    // ===================================

    void initializeDisplay() 
    {
        // changed (Jal): search everything inside the stat window, so objects can be nested in banners/frames
        foreach (Transform child in display.GetComponentsInChildren<Transform>(true)) 
        {
            if (child.name == "Name") { nameDisplay = child.gameObject; }
            if (child.name == "Display") { unitDisplay = child.gameObject; }
            if (child.name == "Stat") { statDisplay = child.gameObject; }
            if (child.name == "Type") { typeDisplay = child.gameObject; }
        }
    }



    // ===================================
    //      Unit placement helper
    // ===================================
    // Places the selected unit where the player clicked, if that spot suits its type and they can afford it
    void rayCastandPlace(int index)
    {
        // don't place a tower when clicking on UI (settings panel, stat window, etc.)
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 10000f, hitMask))
        {
            // changed (Jal): Hill units go on hill tops, Ground on the floor, Hybrid on either; never on another tower
            if (canPlaceHere(unitList[index].type, hit) && !spotTaken(hit.point))
            {
                // pay for the unit; if there's a GameManager and they can't afford it, keep the phantom and stop
                if (GameManager.Instance != null && !GameManager.Instance.TrySpendCoins(unitList[index].cost)) return;

                Vector3 hitPos = hit.point;
                Vector3 yOffset = new Vector3(0f, phantom.GetComponent<MeshRenderer>().bounds.size.y / 2, 0f);
                GameObject tower = Instantiate(unitList[index].unitModel, hitPos + yOffset, Quaternion.identity);
                tower.GetComponent<UnitStat>().initializeUnit(unitList[index]);
                tower.tag = "Towers";
                UISound.Play(s => s.place);

                createRange(tower.transform, tower.GetComponent<UnitStat>().range, yOffset);
                tower.transform.GetChild(0).gameObject.SetActive(false);
                currentUnit = DESELECTED;
                Destroy(phantom);

                handManager.removeInvUnit(index);
                cardBar.GetChild(lastPress).GetComponent<Hover>().endRoutine();
            }
            else
            {
                UISound.Play(s => s.error);   // added (Gmo): clicked a spot where this tower can't go
            }
        }
    }

    // Which ground each unit type may stand on (added by Jal)
    bool canPlaceHere(UnitData.unitType type, RaycastHit hit)
    {
        bool onGround = hit.collider.CompareTag("PlayableArea");
        bool onHill = hit.collider.CompareTag("Hill");

        // added (Jal): on a hill, the tower's whole base has to fit on the pad, not just the point under the mouse
        if (onHill && phantom != null)
        {
            Bounds pad = hit.collider.bounds;
            Bounds body = phantom.GetComponent<MeshRenderer>().bounds;
            Vector3 d = hit.point - pad.center; d.y = 0f;
            float half = Mathf.Max(body.extents.x, body.extents.z);
            onHill = d.magnitude + half <= pad.extents.x;
        }

        switch (type)
        {
            case UnitData.unitType.Hill:   return onHill;
            case UnitData.unitType.Hybrid: return onHill || onGround;
            default:                       return onGround;   // Ground and Farm
        }
    }

    // Is a tower already standing here? (added by Jal)
    bool spotTaken(Vector3 point)
    {
        foreach (GameObject t in GameObject.FindGameObjectsWithTag("Towers"))
        {
            if (t.transform.parent != null) continue;        // skip the stat-window preview copy
            Vector3 d = t.transform.position - point; d.y = 0f;
            if (d.magnitude < minTowerGap) return true;
        }
        return false;
    }
    void createRange(Transform currUnit, float range, Vector3 yOff) 
    {
        GameObject rangeObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rangeObj.name = "range disc";
        Destroy(rangeObj.GetComponent<Collider>());
        rangeObj.transform.SetParent(currUnit, false);

        // changed (Jal): float just above the road so the path can't hide it
        Vector3 feet = currUnit.position - yOff;
        rangeObj.transform.position = feet + Vector3.up * rangeLift;

        Vector3 s = currUnit.lossyScale;
        rangeObj.transform.localScale = new Vector3(
            range * 2f / s.x,
            0.01f / s.y,
            range * 2f / s.z);

        Renderer r = rangeObj.GetComponent<Renderer>();
        r.material = rangeMat;
        r.material.color = rangeOkColor;                                      // added (Jal)
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // added (Jal): no dark shadow under the circle
        r.receiveShadows = false;
    }
    string unitInfoDebug(int a)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine();
        sb.Append("Name: " + unitList[a].unitName);
        sb.AppendLine();
        sb.Append($"Type: {unitList[a].type}");
        sb.AppendLine();
        sb.Append($"Dmg: {unitList[a].damage} \t Spa: {unitList[a].spa} \t Rng: {unitList[a].range}");

        return sb.ToString();

    }

    void phantomToMouse() 
    {
        if (currentUnit == DESELECTED) return;   // added (Jal): the phantom is being removed this frame

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, 10000f, hitMask))
        {
            if (!hit.collider.gameObject.CompareTag("Phantom"))
            {
                Vector3 hitPos = hit.point;
                Vector3 yOffset = new Vector3(0f, phantom.GetComponent<MeshRenderer>().bounds.size.y/2, 0f);
                phantom.transform.position = hitPos + yOffset;
                phantom.transform.GetChild(0).gameObject.SetActive(true);

                bool ok = canPlaceHere(unitList[currentUnit].type, hit) && !spotTaken(hit.point)
                && (GameManager.Instance == null || GameManager.Instance.coins >= unitList[currentUnit].cost);   // added (Gmo): red if you can't afford it
                phantom.transform.GetChild(0).GetComponent<Renderer>().material.color = ok ? rangeOkColor : rangeBadColor;
            }
        }
    }


      bool isNumKeyPressed() 
    {
        // only check keys that have a unit in the list (stops errors when pressing a key with no unit) (added by Jal)
        for (int i = 0; i < digits.Length && i < unitList.Count; i++) 
        {
            if (Keyboard.current[digits[i]].wasPressedThisFrame) { selectUnit(i); return true; }
        }
        return false;
    }

    // Picks (or un-picks) the unit in hand slot i. Used by the 1-5 keys and by clicking a card (added by Jal)
    public void selectUnit(int i)
    {
        if (i < 0 || i >= unitList.Count) return;   // empty slot

        // same slot again = cancel
        if (currentUnit == i) { currentUnit = DESELECTED; Destroy(phantom); cardBar.GetChild(i).GetComponent<Hover>().endRoutine(); lastPress = -1; return; }
        if (phantom) { Destroy(phantom); }

        currentUnit = i;

        phantom = Instantiate(unitList[i].unitModel);
        Vector3 yOffset = new Vector3(0f, phantom.GetComponent<MeshRenderer>().bounds.size.y / 2, 0f);
        createRange(phantom.transform, unitList[i].range, yOffset);

        if (lastPress != i && lastPress != -1) 
        {
            cardBar.GetChild(lastPress).GetComponent<Hover>().endRoutine();
        }
        cardBar.GetChild(i).GetComponent<Hover>().startRoutine();
        lastPress = i;
    }

    public void closeRangeLast() 
    {
        if (lastSelected == null) return;   // added (Jal): nothing selected (e.g. the tower was just sold)
        lastSelected.transform.GetChild(0).gameObject.SetActive(false);
    }

    public void updList()
    {
        unitList = handManager.unitList;
    }
}