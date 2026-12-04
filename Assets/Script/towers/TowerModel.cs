using UnityEngine;

// Spawns the character on top of the tower base and plays its attack animation.
// Added at runtime (not in the prefab) so Bao's code still finds the range disc as child 0.
public class TowerModel : MonoBehaviour
{
    public GameObject modelPrefab;   // character prefab with an Animator
    public float modelScale = 1f;    // character size in world units

    Animator anim;

    void Start()
    {
        Transform model = transform.Find("Model");   // the stat-window copy already has one

        if (model == null)
        {
            Vector3 top = transform.position + Vector3.up * GetComponent<Renderer>().bounds.extents.y;
            model = Instantiate(modelPrefab, top, transform.rotation, transform).transform;
            model.name = "Model";

            Vector3 s = transform.lossyScale;   // undo the base's scale so the character isn't squashed
            model.localScale = new Vector3(modelScale / s.x, modelScale / s.y, modelScale / s.z);
        }

        // match the base's layer so the stat-window preview camera sees the character too
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = gameObject.layer;

        anim = model.GetComponentInChildren<Animator>();
    }

    public void PlayAttack()
    {
        if (anim != null) anim.SetTrigger("Attack");
    }
}