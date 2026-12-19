using UnityEngine;

// カメラ追従：プレイヤーをなめらかに追い、X座標の移動範囲を制限する
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;    // 追従対象（プレイヤー）
    [SerializeField] private float smoothSpeed = 5f; // 追従のなめらかさ
    [SerializeField] private float minX = 0f;  // カメラXの下限
    [SerializeField] private float maxX = 22f;   // カメラXの上限

    private void Start()
    {
        // ステージ幅に合わせてカメラ上限を決める（36幅ステージ対応）
        maxX = Mathf.Max(8f, LevelBuilder.StageWidth - 8f);
        // 対象が未設定ならプレイヤーをタグで探す
        if (target == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) target = playerObj.transform;
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) target = playerObj.transform;
        }
        if (target == null) return;
        // Xは範囲内に収め、Yは登攀区間が見えるよう0〜3で追従する
        float clampedX = Mathf.Clamp(target.position.x, minX, maxX);
        float clampedY = Mathf.Clamp(target.position.y - 1f, 0f, 3f);
        Vector3 desired = new Vector3(clampedX, clampedY, transform.position.z);
        transform.position = Vector3.Lerp(transform.position, desired, smoothSpeed * Time.deltaTime);
    }
}
