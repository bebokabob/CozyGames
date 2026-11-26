using UnityEngine;

/// <summary>
/// Управляет привязкой 4 видов оружия к корпусу героя/отряда, 2-костной кинематикой обеих рук (IK),
/// наклоном корпуса в сторону стрейфа, поворотом головы на цель и отдачей ствола вместе с кистями.
/// </summary>
public class HeroRigController : MonoBehaviour
{
    public Animator animator;
    public Transform weaponSocket;
    public GameObject[] weaponModels = new GameObject[4];
    public Transform firePoint;

    private struct WeaponGripProfile
    {
        public Vector3 chestOffset;
        public Vector3 eulerOffset;
        public Vector3 rightHandLocal;
        public Vector3 leftHandLocal;
        public Vector3 muzzleLocal;
        public Vector3 rightHandAimEuler;
        public Vector3 leftHandAimEuler;
        public float recoilZ;
        public float recoilPitch;
    }

    // Координаты локальны внутри модели оружия FBX (до умножения на localScale = 1.35f -> Unity +Z вперёд!)
    private static readonly WeaponGripProfile[] Profiles =
    {
        // 0: Автомат (тактический двуручный хват у правого плеча/груди)
        new WeaponGripProfile
        {
            chestOffset = new Vector3(0.14f, -0.04f, 0.34f),
            eulerOffset = new Vector3(1.5f, -5.0f, 0f),
            rightHandLocal = new Vector3(0.01f, -0.07f, 0.05f),
            leftHandLocal  = new Vector3(-0.02f, -0.05f, 0.30f),
            muzzleLocal    = new Vector3(0f, 0.04f, 0.67f),
            rightHandAimEuler = new Vector3(10f, 0f, -65f),
            leftHandAimEuler  = new Vector3(12f, 20f, 65f),
            recoilZ = 0.075f, recoilPitch = 6.5f
        },
        // 1: Лазерная пушка Fallout (массивная двуручная пушка)
        new WeaponGripProfile
        {
            chestOffset = new Vector3(0.15f, -0.05f, 0.35f),
            eulerOffset = new Vector3(1.0f, -4.5f, 0f),
            rightHandLocal = new Vector3(0.01f, -0.09f, 0.07f),
            leftHandLocal  = new Vector3(-0.04f, -0.06f, 0.34f),
            muzzleLocal    = new Vector3(0f, 0.04f, 0.92f),
            rightHandAimEuler = new Vector3(8f, 0f, -65f),
            leftHandAimEuler  = new Vector3(10f, 18f, 65f),
            recoilZ = 0.13f, recoilPitch = 10.5f
        },
        // 2: 6-ствольный Миниган (хват ниже у бедра: правая за заднюю ручку, левая сверху за ручку переноски)
        new WeaponGripProfile
        {
            chestOffset = new Vector3(0.19f, -0.22f, 0.30f),
            eulerOffset = new Vector3(3.0f, -4.0f, 0f),
            rightHandLocal = new Vector3(0.02f, 0.08f, -0.26f),
            leftHandLocal  = new Vector3(-0.02f, 0.19f, 0.05f),
            muzzleLocal    = new Vector3(0f, 0.04f, 0.86f),
            rightHandAimEuler = new Vector3(0f, 0f, -35f),
            leftHandAimEuler  = new Vector3(0f, 0f, 10f),
            recoilZ = 0.055f, recoilPitch = 4.0f
        },
        // 3: Ракетница-базука (на правом плече, правая рука на рукоятке, левая придерживает трубу спереди)
        new WeaponGripProfile
        {
            chestOffset = new Vector3(0.22f, 0.14f, 0.14f),
            eulerOffset = new Vector3(-2.5f, -2.0f, 0f),
            rightHandLocal = new Vector3(0.01f, -0.09f, 0.04f),
            leftHandLocal  = new Vector3(-0.06f, -0.08f, 0.25f),
            muzzleLocal    = new Vector3(0f, 0.05f, 0.88f),
            rightHandAimEuler = new Vector3(5f, 0f, -65f),
            leftHandAimEuler  = new Vector3(8f, 15f, 70f),
            recoilZ = 0.18f, recoilPitch = 14.0f
        }
    };

    private Transform _hips;
    private Transform _spine;
    private Transform _chest;
    private Transform _upperChest;
    private Transform _head;

    private Transform _rShoulder, _rUpper, _rLower, _rHand;
    private Transform _lShoulder, _lUpper, _lLower, _lHand;

    private WeaponType _weaponType = WeaponType.AssaultRifle;
    private int _weaponIdx;
    private float _recoil;
    private float _strafeVel;
    private float _smoothStrafe;
    private float _barrelRoll;
    private bool _isFiringMinigun;
    private Transform _lookTarget;
    private bool _isDead;

    private Vector3 _curSocketOffset;
    private Vector3 _curSocketEuler;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        ResolveBones();
        EnsureSocketAndModels();
        ApplyProfileImmediate();
    }

    private void ResolveBones()
    {
        if (animator != null && animator.isHuman)
        {
            _hips       = animator.GetBoneTransform(HumanBodyBones.Hips);
            _spine      = animator.GetBoneTransform(HumanBodyBones.Spine);
            _chest      = animator.GetBoneTransform(HumanBodyBones.Chest);
            _upperChest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            _head       = animator.GetBoneTransform(HumanBodyBones.Head);

            _rShoulder  = animator.GetBoneTransform(HumanBodyBones.RightShoulder);
            _rUpper     = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _rLower     = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            _rHand      = animator.GetBoneTransform(HumanBodyBones.RightHand);

            _lShoulder  = animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
            _lUpper     = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _lLower     = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _lHand      = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        }

        Transform root = animator != null ? animator.transform : transform;
        if (_hips == null) _hips = FindRecursive(root, "Hips");
        if (_spine == null) _spine = FindRecursive(root, "Spine");
        if (_chest == null) _chest = FindRecursive(root, "Chest");
        if (_upperChest == null) _upperChest = FindRecursive(root, "UpperChest") ?? _chest;
        if (_head == null) _head = FindRecursive(root, "Head");

        if (_rUpper == null) _rUpper = FindRecursive(root, "RightArm");
        if (_rLower == null) _rLower = FindRecursive(root, "RightForeArm");
        if (_rHand == null)  _rHand  = FindRecursive(root, "RightHand");

        if (_lUpper == null) _lUpper = FindRecursive(root, "LeftArm");
        if (_lLower == null) _lLower = FindRecursive(root, "LeftForeArm");
        if (_lHand == null)  _lHand  = FindRecursive(root, "LeftHand");
    }

    private void EnsureSocketAndModels()
    {
        if (weaponSocket == null)
        {
            var found = transform.Find("WeaponSocket");
            if (found != null) weaponSocket = found;
            else
            {
                var go = new GameObject("WeaponSocket");
                go.transform.SetParent(transform, false);
                weaponSocket = go.transform;
            }
        }

        if (weaponModels == null || weaponModels.Length < 4)
            weaponModels = new GameObject[4];

        for (int i = 0; i < 4; i++)
        {
            if (weaponModels[i] == null)
            {
                Transform t = weaponSocket.Find($"WeaponModel_{i}") ?? transform.Find($"WeaponModel_{i}");
                if (t != null) weaponModels[i] = t.gameObject;
            }
            if (weaponModels[i] != null && weaponModels[i].transform.parent != weaponSocket)
            {
                weaponModels[i].transform.SetParent(weaponSocket, false);
                weaponModels[i].transform.localPosition = Vector3.zero;
                weaponModels[i].transform.localRotation = Quaternion.identity;
            }
        }
    }

    private void ApplyProfileImmediate()
    {
        var p = Profiles[Mathf.Clamp(_weaponIdx, 0, Profiles.Length - 1)];
        _curSocketOffset = p.chestOffset;
        _curSocketEuler = p.eulerOffset;
    }

    public void SetWeaponType(WeaponType type)
    {
        _weaponType = type;
        _weaponIdx = Mathf.Clamp((int)type, 0, 3);
        for (int i = 0; i < weaponModels.Length; i++)
        {
            if (weaponModels[i] != null)
                weaponModels[i].SetActive(i == _weaponIdx);
        }
    }

    public void SetMoveState(float normalizedVelX, Transform lookTarget, bool minigunSpinning)
    {
        _strafeVel = Mathf.Clamp(normalizedVelX, -1f, 1f);
        _lookTarget = lookTarget;
        _isFiringMinigun = minigunSpinning && _weaponType == WeaponType.MachineGun;
    }

    public void TriggerRecoil()
    {
        _recoil = 1f;
    }

    public void SetDead(bool dead)
    {
        _isDead = dead;
        if (weaponSocket != null)
            weaponSocket.gameObject.SetActive(!dead);
    }

    private void LateUpdate()
    {
        if (_isDead) return;
        if (weaponSocket == null) return;

        float dt = Time.deltaTime;
        _smoothStrafe = Mathf.Lerp(_smoothStrafe, _strafeVel, dt * 12f);
        _recoil = Mathf.Lerp(_recoil, 0f, dt * 16f);

        if (_isFiringMinigun)
            _barrelRoll = (_barrelRoll + dt * 900f) % 360f;
        else
            _barrelRoll = Mathf.MoveTowards(_barrelRoll, 0f, dt * 240f);

        // 1. Динамический наклон корпуса при стрейфе и лёгкий взгляд на врага (до решения IK!)
        ApplyTorsoLeanAndAim();

        // 2. Позиционируем сокет оружия относительно груди с учётом плавного перехода между типами пушек и отдачи
        var prof = Profiles[_weaponIdx];
        _curSocketOffset = Vector3.Lerp(_curSocketOffset, prof.chestOffset, dt * 14f);
        _curSocketEuler = Vector3.Lerp(_curSocketEuler, prof.eulerOffset, dt * 14f);

        Vector3 anchorPos = _upperChest != null ? _upperChest.position : transform.position + Vector3.up * 1.32f;
        Quaternion anchorRot = transform.rotation;
        if (_upperChest != null)
        {
            // Берем плавное покачивание груди по высоте/наклону, сохраняя прицел вперёд
            Vector3 up = _upperChest.up;
            anchorRot = Quaternion.LookRotation(transform.forward, up);
        }

        Vector3 recoilShift = new Vector3(0f, _recoil * 0.015f, -_recoil * prof.recoilZ);
        float recoilPitch = -_recoil * prof.recoilPitch;
        float spinJitter = _isFiringMinigun ? Mathf.Sin(_barrelRoll * Mathf.Deg2Rad) * 4.5f : 0f;

        weaponSocket.position = anchorPos + anchorRot * (_curSocketOffset + recoilShift);
        weaponSocket.rotation = anchorRot * Quaternion.Euler(_curSocketEuler.x + recoilPitch, _curSocketEuler.y, _curSocketEuler.z + spinJitter);

        // 3. Обновляем firePoint ровно на кончике ствола активного оружия
        Transform activeModel = weaponModels[_weaponIdx] != null ? weaponModels[_weaponIdx].transform : weaponSocket;
        if (firePoint != null)
        {
            firePoint.position = activeModel.TransformPoint(prof.muzzleLocal);
            firePoint.rotation = weaponSocket.rotation;
        }

        // 4. Аналитический 2-Bone IK для правой и левой рук прямо на рукояти оружия!
        Vector3 rTarget = activeModel.TransformPoint(prof.rightHandLocal);
        Vector3 lTarget = activeModel.TransformPoint(prof.leftHandLocal);

        Vector3 rPole = transform.TransformPoint(new Vector3(0.55f, 0.90f, 0.05f));
        Vector3 lPole = transform.TransformPoint(new Vector3(-0.52f, 0.90f, 0.25f));

        if (_rUpper != null && _rLower != null && _rHand != null)
        {
            SolveTwoBoneIK(_rUpper, _rLower, _rHand, rTarget, rPole);
            AlignHandToTarget(_rHand, _rLower.position, rTarget, weaponSocket.forward);
        }
        if (_lUpper != null && _lLower != null && _lHand != null)
        {
            SolveTwoBoneIK(_lUpper, _lLower, _lHand, lTarget, lPole);
            AlignHandToTarget(_lHand, _lLower.position, lTarget, weaponSocket.forward);
        }
    }

    private static void AlignHandToTarget(Transform hand, Vector3 elbowPos, Vector3 targetPos, Vector3 gunForward)
    {
        Vector3 wristDir = (targetPos - elbowPos).sqrMagnitude > 0.001f
            ? (targetPos - elbowPos).normalized
            : gunForward;
        Vector3 desiredDir = Vector3.Slerp(wristDir, gunForward, 0.35f).normalized;
        if (hand.up.sqrMagnitude > 0.001f)
            hand.rotation = Quaternion.FromToRotation(hand.up, desiredDir) * hand.rotation;
    }

    private void ApplyTorsoLeanAndAim()
    {
        // При резком беге влево/вправо бёдра слегка кренятся и заворачивают в сторону шага,
        // а грудь и плечи удерживают оружие к цели
        if (_hips != null)
        {
            Quaternion hipLean = Quaternion.AngleAxis(-_smoothStrafe * 8f, transform.forward)
                               * Quaternion.AngleAxis(_smoothStrafe * 12f, transform.up);
            _hips.rotation = hipLean * _hips.rotation;
        }

        if (_spine != null)
        {
            Quaternion spineCounter = Quaternion.AngleAxis(-_smoothStrafe * 5f, transform.up)
                                    * Quaternion.AngleAxis(_recoil * 3.5f, transform.right);
            _spine.rotation = spineCounter * _spine.rotation;
        }

        if (_head != null)
        {
            float lookYaw = 0f;
            if (_lookTarget != null)
            {
                Vector3 toTarget = _lookTarget.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.25f)
                {
                    float ang = Vector3.SignedAngle(transform.forward, toTarget.normalized, Vector3.up);
                    lookYaw = Mathf.Clamp(ang * 0.45f, -24f, 24f);
                }
            }
            _head.rotation = Quaternion.AngleAxis(lookYaw, Vector3.up) * _head.rotation;
        }
    }

    private static void SolveTwoBoneIK(Transform upper, Transform lower, Transform hand, Vector3 targetPos, Vector3 polePos)
    {
        Vector3 a = upper.position;
        Vector3 b = lower.position;
        Vector3 c = hand.position;

        float lenAB = Vector3.Distance(a, b);
        float lenBC = Vector3.Distance(b, c);
        if (lenAB < 0.01f || lenBC < 0.01f) return;

        Vector3 toTarget = targetPos - a;
        float targetDist = Mathf.Clamp(toTarget.magnitude, 0.04f, (lenAB + lenBC) * 0.995f);
        Vector3 dirAT = toTarget.normalized;

        float cosAngle = Mathf.Clamp((lenAB * lenAB + targetDist * targetDist - lenBC * lenBC) / (2f * lenAB * targetDist), -1f, 1f);
        float angle = Mathf.Acos(cosAngle);

        Vector3 poleDir = polePos - a;
        Vector3 bendAxis = Vector3.Cross(dirAT, poleDir);
        if (bendAxis.sqrMagnitude < 1e-5f) bendAxis = Vector3.up;
        bendAxis.Normalize();

        Vector3 bendPerp = Vector3.Cross(bendAxis, dirAT).normalized;
        if (Vector3.Dot(bendPerp, poleDir) < 0f) bendPerp = -bendPerp;

        Vector3 desiredElbow = a + (dirAT * Mathf.Cos(angle) + bendPerp * Mathf.Sin(angle)) * lenAB;

        // 1. Вращаем плечо (upper) к desiredElbow
        Vector3 currentAB = (lower.position - upper.position).normalized;
        Vector3 desiredAB = (desiredElbow - upper.position).normalized;
        if (currentAB.sqrMagnitude > 1e-5f && desiredAB.sqrMagnitude > 1e-5f)
            upper.rotation = Quaternion.FromToRotation(currentAB, desiredAB) * upper.rotation;

        // 2. Вращаем предплечье (lower) от нового положения локтя к targetPos
        Vector3 currentBC = (hand.position - lower.position).normalized;
        Vector3 desiredBC = (targetPos - lower.position).normalized;
        if (currentBC.sqrMagnitude > 1e-5f && desiredBC.sqrMagnitude > 1e-5f)
            lower.rotation = Quaternion.FromToRotation(currentBC, desiredBC) * lower.rotation;
    }

    private static Transform FindRecursive(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var r = FindRecursive(root.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }
}
