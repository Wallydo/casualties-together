using System.Collections.Generic;
using UnityEngine;

namespace Together;

//Makes a swing's animation longer to match a melee reach bonus (Body_Attack_MultiplayerPatch.MeleeReachBonus). Melee only - Wallydo
//
// Body.Attack creates AttackInfo.attackAnim itself and overwrites its scale with (+-1, 1, 1), so the root cannot be
// scaled. Instead the swing gets a template made of an empty root with the real animation inside it, stretched
// along the swing. The game creates and aims the root as usual and the stretched animation plays inside.
// The reach bonus is synced on the body, so every machine picks the same template for the same swing.
public static class MeleeReachAnim {
    // templates sit under an inactive holder so their animations never run. copies the game makes are active.
    static Transform holder;
    static readonly Dictionary<long, GameObject> Templates = new Dictionary<long, GameObject>();
    const int MaxTemplates = 64;

    // the animation to use for a swing of this reach. gives the original back when there is nothing to stretch.
    public static GameObject Widened(GameObject anim, float baseDistance, float bonus) {
        if (anim == null || baseDistance <= 0f || bonus <= 0f) {
            return anim;
        }
        // tenths are plenty and keep the number of templates small
        int stretch10 = Mathf.RoundToInt((baseDistance + bonus) / baseDistance * 10f);
        if (stretch10 <= 10) {
            return anim;
        }
        long key = ((long)anim.GetInstanceID() << 16) ^ (uint)stretch10;
        if (Templates.TryGetValue(key, out GameObject template) && template != null) {
            return template;
        }

        if (holder == null) {
            GameObject h = new GameObject("MeleeReachAnimTemplates");
            h.SetActive(false);
            Object.DontDestroyOnLoad(h);
            holder = h.transform;
        }
        if (Templates.Count >= MaxTemplates) {
            foreach (GameObject old in Templates.Values) {
                if (old != null) {
                    Object.Destroy(old);
                }
            }
            Templates.Clear();
        }

        template = new GameObject(anim.name + "_reach" + stretch10);
        template.transform.SetParent(holder, false);
        template.AddComponent<MeleeReachAnimRoot>();
        GameObject inner = Object.Instantiate(anim, template.transform);
        inner.transform.localPosition = Vector3.zero;
        inner.transform.localRotation = Quaternion.identity;
        // the game replaces the animation's own scale with (+-1, 1, 1), so 1 is the normal size here
        inner.transform.localScale = new Vector3(stretch10 / 10f, 1f, 1f);
        Templates[key] = template;
        return template;
    }
}

// the real animation removes itself when it ends. this removes the empty root left behind.
public class MeleeReachAnimRoot : MonoBehaviour {
    float age;

    void Update() {
        age += Time.deltaTime;
        if (transform.childCount == 0 || age > 5f) {
            Destroy(gameObject);
        }
    }
}
