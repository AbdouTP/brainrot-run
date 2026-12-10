using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// Infinite procedural track: pooled road segments, decor, obstacle rows, coins
    /// and power-ups. Every obstacle row keeps at least one passable lane and rows
    /// are spaced so a lane change is always possible in time.
    /// </summary>
    public class TrackManager : MonoBehaviour
    {
        private enum Pattern { Single, Double, Triple, MovingCar, CarJam, Breather }

        private struct Cell
        {
            public ObstacleDefinition def;
            public int cars;       // > 1 for a traffic jam
            public bool moving;
            public bool Empty => def == null;
            public bool Passable => def == null || def.kind != ObstacleKind.Solid;
        }

        public static TrackManager Instance { get; private set; }

        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public readonly List<Pickup> Pickups = new List<Pickup>();
        public float TotalShift { get; private set; }

        private GameDatabase _db;
        private GameConfig _cfg;
        private ObstacleDatabase _obs;
        private ObjectPool _pool;
        private System.Random _rng;
        private readonly List<TrackSegment> _segments = new List<TrackSegment>();
        private readonly Stack<TrackSegment> _freeSegments = new Stack<TrackSegment>();
        private float _segmentsEnd;
        private float _nextRowZ;
        private float _lastPowerUpZ = -9999f;
        private int _lastSegmentBiome = -1;
        private Pattern _nextPattern = Pattern.Single;
        private float _speedHint;
        private int _coinLane = 1;
        private bool _highQuality = true;
        private Material _propsMaterial;
        private readonly Cell[] _cells = new Cell[3];
        private readonly List<ObstacleDefinition> _candidates = new List<ObstacleDefinition>();

        public event Action<Obstacle> MovingObstacleActivated;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Init(GameDatabase db, int seed)
        {
            _db = db;
            _cfg = db.config != null ? db.config : GameConfig.Instance;
            _obs = db.obstacles;
            _rng = new System.Random(seed);
            _highQuality = GameServices.HighQuality;
            _propsMaterial = _obs != null ? _obs.propsMaterial : null;
            var poolGo = new GameObject("Pool");
            poolGo.transform.SetParent(transform, false);
            _pool = poolGo.AddComponent<ObjectPool>();
            _segmentsEnd = -_cfg.segmentLength;
            _nextRowZ = _cfg.safeStartDistance;
            _speedHint = _cfg.startSpeed;
            if (_obs != null && _obs.coinPrefab != null)
                _pool.Prewarm("coin", () => Instantiate(_obs.coinPrefab), 80);
            Tick(0f, _cfg.startSpeed, 0f);
        }

        public float LaneX(int lane) => (lane - 1) * _cfg.laneWidth;

        public int BiomeCount => _db != null ? _db.biomes.Count : 0;

        public int BiomeIndexAt(float runDistance)
        {
            int n = BiomeCount;
            if (n == 0) return 0;
            return ((int)(Mathf.Max(0f, runDistance) / Mathf.Max(50f, _cfg.biomeLength))) % n;
        }

        public BiomeData Biome(int index) => BiomeCount > 0 ? _db.biomes[Mathf.Clamp(index, 0, BiomeCount - 1)] : null;

        // ------------------------------------------------------------------ main update
        public void Tick(float playerZ, float speed, float dt)
        {
            if (_cfg == null) return;
            _speedHint = Mathf.Max(speed, _cfg.startSpeed);
            float ahead = playerZ + _cfg.segmentsAhead * _cfg.segmentLength;
            int guard = 0;
            while (_segmentsEnd < ahead && guard++ < 20) SpawnSegment();
            guard = 0;
            while (_nextRowZ < _segmentsEnd - 8f && guard++ < 20) GenerateRow();
            while (_segments.Count > 1 && _segments[0].startZ + _cfg.segmentLength < playerZ - 25f) RecycleSegment(_segments[0]);
            UpdateMovingObstacles(playerZ, dt);
        }

        /// <summary>Floating origin: keeps coordinates small on very long runs.</summary>
        public void ShiftOrigin(float amount)
        {
            TotalShift += amount;
            foreach (var s in _segments)
            {
                s.startZ -= amount;
                var p = s.transform.position;
                s.transform.position = new Vector3(p.x, p.y, p.z - amount);
            }
            _segmentsEnd -= amount;
            _nextRowZ -= amount;
            _lastPowerUpZ -= amount;
        }

        /// <summary>Removes obstacles in a z range (after a revive).</summary>
        public void ClearObstacles(float fromZ, float toZ)
        {
            foreach (var o in Obstacles)
            {
                if (o == null || o.destroyed) continue;
                float z = o.transform.position.z;
                if (z >= fromZ && z <= toZ)
                {
                    o.destroyed = true;
                    o.gameObject.SetActive(false);
                }
            }
        }

        // ------------------------------------------------------------------ segments
        private void SpawnSegment()
        {
            float z = _segmentsEnd;
            int biomeIndex = BiomeIndexAt(z + TotalShift);
            var biome = Biome(biomeIndex);
            TrackSegment seg = _freeSegments.Count > 0 ? _freeSegments.Pop() : null;
            if (seg == null)
            {
                var go = new GameObject("Segment");
                go.transform.SetParent(transform, false);
                seg = go.AddComponent<TrackSegment>();
            }
            seg.gameObject.SetActive(true);
            seg.startZ = z;
            seg.biomeIndex = biomeIndex;
            seg.transform.position = new Vector3(0f, 0f, z);

            // road
            string roadPath = _obs != null ? _obs.roadModel : "Models/Environment/env_road";
            var road = _pool.Get("road", () => CreateModelObject("Road", roadPath), seg.transform);
            if (road != null)
            {
                road.transform.localPosition = Vector3.zero;
                road.transform.localRotation = Quaternion.identity;
                if (biome != null) ResourceCache.ApplyMaterials(road.gameObject, new[] { biome.roadMaterial, biome.groundMaterial });
                seg.road = road;
            }

            if (biome != null)
            {
                SpawnDecor(seg, biome);
                if (_lastSegmentBiome >= 0 && biomeIndex != _lastSegmentBiome && _obs != null)
                {
                    var gate = _pool.Get("gate", () => CreateModelObject("Gate", _obs.biomeGateModel), seg.transform);
                    if (gate != null)
                    {
                        gate.transform.localPosition = new Vector3(0f, 0f, 2f);
                        gate.transform.localRotation = Quaternion.identity;
                        gate.transform.localScale = Vector3.one;
                        seg.items.Add(gate);
                    }
                }
            }
            _lastSegmentBiome = biomeIndex;
            _segments.Add(seg);
            _segmentsEnd += _cfg.segmentLength;
        }

        private void RecycleSegment(TrackSegment seg)
        {
            _segments.Remove(seg);
            foreach (var item in seg.items)
            {
                if (item == null) continue;
                var o = item.GetComponent<Obstacle>();
                if (o != null) Obstacles.Remove(o);
                var p = item.GetComponent<Pickup>();
                if (p != null) Pickups.Remove(p);
                _pool.Release(item);
            }
            seg.items.Clear();
            if (seg.road != null) { _pool.Release(seg.road); seg.road = null; }
            seg.gameObject.SetActive(false);
            _freeSegments.Push(seg);
        }

        private GameObject CreateModelObject(string name, string modelPath)
        {
            var go = new GameObject(name);
            ResourceCache.InstantiateModel(modelPath, go.transform, _propsMaterial);
            return go;
        }

        private TrackSegment SegmentAt(float z)
        {
            for (int i = _segments.Count - 1; i >= 0; i--)
                if (z >= _segments[i].startZ) return _segments[i];
            return _segments.Count > 0 ? _segments[0] : null;
        }

        // ------------------------------------------------------------------ decor
        private float Range(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
        private float Chance => (float)_rng.NextDouble();

        private DecorEntry PickDecor(List<DecorEntry> list)
        {
            float total = 0f;
            foreach (var e in list) total += Mathf.Max(0f, e.weight);
            float r = Range(0f, total);
            foreach (var e in list)
            {
                r -= Mathf.Max(0f, e.weight);
                if (r <= 0f) return e;
            }
            return list[list.Count - 1];
        }

        private void SpawnDecor(TrackSegment seg, BiomeData b)
        {
            float L = _cfg.segmentLength;
            for (int side = -1; side <= 1; side += 2)
            {
                if (b.farDecor.Count > 0)
                {
                    float cursor = Range(0f, 2f);
                    int guard = 0;
                    while (cursor < L && guard++ < 12)
                    {
                        var e = PickDecor(b.farDecor);
                        float z = cursor + e.footprint * 0.5f;
                        SpawnDecorItem(seg, e, side * Range(e.minX, e.maxX), z, side);
                        cursor += e.footprint + Range(0.4f, 2.5f) * (_highQuality ? 1f : 2.5f);
                    }
                }
                if (b.nearDecor.Count > 0 && b.nearSpacing > 1f)
                {
                    for (float z = Range(1f, b.nearSpacing); z < L; z += b.nearSpacing)
                    {
                        if (!_highQuality && Chance < 0.5f) continue;
                        SpawnDecorItem(seg, PickDecor(b.nearDecor), side * b.nearX, z, side);
                    }
                }
            }
        }

        private void SpawnDecorItem(TrackSegment seg, DecorEntry e, float x, float localZ, int side)
        {
            if (string.IsNullOrEmpty(e.modelPath)) return;
            var po = _pool.Get("decor:" + e.modelPath, () => CreateModelObject("Decor", e.modelPath), seg.transform);
            if (po == null) return;
            float yaw = 0f;
            if (e.faceRoad) yaw = side > 0 ? -90f : 90f;
            if (e.randomYaw) yaw = Range(0f, 360f);
            po.transform.localPosition = new Vector3(x, 0f, localZ);
            po.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            po.transform.localScale = Vector3.one * Range(e.minScale, e.maxScale);
            seg.items.Add(po);
        }

        // ------------------------------------------------------------------ rows
        private ObstacleDefinition PickDef(Func<ObstacleDefinition, bool> filter, float runDistance, int mask)
        {
            if (_obs == null) return null;
            _candidates.Clear();
            float total = 0f;
            foreach (var d in _obs.obstacles)
            {
                if (d == null || d.prefab == null) continue;
                if ((d.biomeMask & mask) == 0 || runDistance < d.minDistance) continue;
                if (!filter(d)) continue;
                _candidates.Add(d);
                total += Mathf.Max(0.001f, d.weight);
            }
            if (_candidates.Count == 0) return null;
            float r = Range(0f, total);
            foreach (var d in _candidates)
            {
                r -= Mathf.Max(0.001f, d.weight);
                if (r <= 0f) return d;
            }
            return _candidates[_candidates.Count - 1];
        }

        private static bool StaticDef(ObstacleDefinition d) => !d.canMove || d.kind == ObstacleKind.Solid;
        private static bool NonSolid(ObstacleDefinition d) => d.kind != ObstacleKind.Solid;
        private static bool JumpOnly(ObstacleDefinition d) => d.kind == ObstacleKind.Jump;
        private static bool CarDef(ObstacleDefinition d) => d.canMove;

        private void GenerateRow()
        {
            float rowZ = _nextRowZ;
            float runDist = rowZ + TotalShift;
            float d = Mathf.Clamp01(runDist / Mathf.Max(100f, _cfg.difficultyRampDistance));
            int biomeIndex = BiomeIndexAt(runDist);
            var biome = Biome(biomeIndex);
            int mask = biome != null ? biome.maskBit : 15;
            Pattern pattern = _nextPattern;
            for (int i = 0; i < 3; i++) _cells[i] = default(Cell);

            switch (pattern)
            {
                case Pattern.Single:
                    _cells[_rng.Next(3)].def = PickDef(StaticDef, runDist, mask);
                    break;
                case Pattern.Double:
                {
                    int free = _rng.Next(3);
                    for (int i = 0; i < 3; i++) if (i != free) _cells[i].def = PickDef(StaticDef, runDist, mask);
                    break;
                }
                case Pattern.Triple:
                {
                    for (int i = 0; i < 3; i++) _cells[i].def = PickDef(StaticDef, runDist, mask);
                    bool anyPass = false;
                    for (int i = 0; i < 3; i++) if (_cells[i].def == null || NonSolid(_cells[i].def)) anyPass = true;
                    if (!anyPass) _cells[_rng.Next(3)].def = PickDef(NonSolid, runDist, mask);
                    break;
                }
                case Pattern.MovingCar:
                {
                    int lane = _rng.Next(3);
                    _cells[lane].def = PickDef(CarDef, runDist, mask);
                    _cells[lane].moving = _cells[lane].def != null;
                    for (int i = 0; i < 3; i++)
                        if (i != lane && Chance < d * 0.5f) _cells[i].def = PickDef(JumpOnly, runDist, mask);
                    break;
                }
                case Pattern.CarJam:
                {
                    int lane = _rng.Next(3);
                    _cells[lane].def = PickDef(CarDef, runDist, mask);
                    _cells[lane].cars = 2 + (Chance < d ? 1 : 0);
                    int other = (lane + 1 + _rng.Next(2)) % 3;
                    if (Chance < 0.3f + d * 0.5f) _cells[other].def = PickDef(NonSolid, runDist, mask);
                    break;
                }
                case Pattern.Breather:
                    break;
            }

            // Safety net: never three solid lanes.
            int solid = 0;
            for (int i = 0; i < 3; i++) if (!_cells[i].Passable) solid++;
            if (solid >= 3) _cells[_rng.Next(3)] = default(Cell);

            // spawn obstacles
            float rowEnd = rowZ;
            for (int lane = 0; lane < 3; lane++)
            {
                var c = _cells[lane];
                if (c.def == null) continue;
                int count = Mathf.Max(1, c.cars);
                for (int k = 0; k < count; k++)
                {
                    float z = rowZ + k * (c.def.halfLength * 2f + 0.5f);
                    SpawnObstacle(c.def, lane, z, c.moving);
                    rowEnd = Mathf.Max(rowEnd, z + c.def.halfLength);
                }
            }

            // next pattern and gap
            _nextPattern = ChooseNextPattern(d, runDist);
            float gapTime = Mathf.Lerp(_cfg.maxRowGapTime, _cfg.minRowGapTime, d) * Range(0.92f, 1.18f);
            float gap = gapTime * _speedHint;
            if (pattern == Pattern.Breather) gap *= 0.6f;
            if (_nextPattern == Pattern.MovingCar) gap = Mathf.Max(gap, 40f);
            gap = Mathf.Max(gap, 10f);
            float nextZ = rowEnd + gap;

            SpawnRowCoins(rowZ, rowEnd, pattern);
            SpawnGapItems(rowEnd, nextZ);
            _nextRowZ = nextZ;
        }

        private Pattern ChooseNextPattern(float d, float runDist)
        {
            float wSingle = Mathf.Lerp(0.45f, 0.12f, d);
            float wDouble = Mathf.Lerp(0.30f, 0.33f, d);
            float wTriple = Mathf.Lerp(0.04f, 0.25f, d);
            float wMoving = runDist < 300f ? 0f : Mathf.Lerp(0.04f, 0.12f, d);
            float wJam = Mathf.Lerp(0.08f, 0.13f, d);
            float wBreather = Mathf.Lerp(0.09f, 0.05f, d);
            float total = wSingle + wDouble + wTriple + wMoving + wJam + wBreather;
            float r = Range(0f, total);
            if ((r -= wSingle) <= 0f) return Pattern.Single;
            if ((r -= wDouble) <= 0f) return Pattern.Double;
            if ((r -= wTriple) <= 0f) return Pattern.Triple;
            if ((r -= wMoving) <= 0f) return Pattern.MovingCar;
            if ((r -= wJam) <= 0f) return Pattern.CarJam;
            return Pattern.Breather;
        }

        private void SpawnObstacle(ObstacleDefinition def, int lane, float z, bool moving)
        {
            var seg = SegmentAt(z);
            if (seg == null || def.prefab == null) return;
            var po = _pool.Get("obs:" + def.id, () => Instantiate(def.prefab), seg.transform);
            if (po == null) return;
            var o = po.GetComponent<Obstacle>();
            if (o == null) o = po.gameObject.AddComponent<Obstacle>();
            o.ResetState();
            o.def = def;
            o.lane = lane;
            o.moving = moving;
            po.transform.localPosition = new Vector3(LaneX(lane), 0f, z - seg.startZ);
            seg.items.Add(po);
            Obstacles.Add(o);
        }

        private void SpawnCoin(int lane, float z, float y)
        {
            if (_obs == null || _obs.coinPrefab == null) return;
            var seg = SegmentAt(z);
            if (seg == null) return;
            var po = _pool.Get("coin", () => Instantiate(_obs.coinPrefab), seg.transform);
            if (po == null) return;
            var p = po.GetComponent<Pickup>();
            if (p == null) return;
            p.ResetState();
            p.baseY = y;
            po.transform.localPosition = new Vector3(LaneX(lane), y, z - seg.startZ);
            po.transform.localRotation = Quaternion.Euler(0f, z * 12f, 0f);
            seg.items.Add(po);
            Pickups.Add(p);
        }

        private void SpawnRowCoins(float rowZ, float rowEnd, Pattern pattern)
        {
            if (Chance > _cfg.coinTrailChance && pattern != Pattern.Breather) return;
            // keep the trail in the same lane when possible
            int lane = _coinLane;
            if (!_cells[lane].Passable || _cells[lane].moving)
            {
                for (int k = 0; k < 3; k++)
                {
                    int l = (lane + 1 + k) % 3;
                    if (_cells[l].Passable && !_cells[l].moving) { lane = l; break; }
                }
            }
            if (!_cells[lane].Passable) return;
            if (pattern == Pattern.Breather && Chance < 0.5f) lane = _rng.Next(3);
            _coinLane = lane;
            float spacing = Mathf.Max(1f, _cfg.coinSpacing);
            var c = _cells[lane];
            if (c.def == null)
            {
                float len = pattern == Pattern.Breather ? 14f : 6f;
                for (float z = rowZ - len; z <= rowEnd + len; z += spacing) SpawnCoin(lane, z, 0.9f);
            }
            else if (c.def.kind == ObstacleKind.Jump || c.def.kind == ObstacleKind.Hole)
            {
                float half = Mathf.Clamp(_speedHint * _cfg.jumpDuration * 0.5f, 3f, 9f);
                int n = Mathf.Max(5, Mathf.RoundToInt(half * 2f / 1.4f));
                for (int i = 0; i <= n; i++)
                {
                    float t = -1f + 2f * i / n;
                    SpawnCoin(lane, rowZ + t * half, 0.9f + _cfg.jumpHeight * 0.95f * (1f - t * t));
                }
            }
            else if (c.def.kind == ObstacleKind.Slide)
            {
                for (float z = rowZ - c.def.halfLength - 3f; z <= rowZ + c.def.halfLength + 3f; z += spacing)
                    SpawnCoin(lane, z, 0.45f);
            }
        }

        private void SpawnGapItems(float rowEnd, float nextZ)
        {
            float start = rowEnd + 3f;
            float end = nextZ - 6f;
            int coinLane = -1;
            if (end - start > 6f && Chance < 0.55f)
            {
                coinLane = _rng.Next(3);
                int count = Mathf.Min(12, Mathf.FloorToInt((end - start) / _cfg.coinSpacing));
                for (int i = 0; i < count; i++) SpawnCoin(coinLane, start + i * _cfg.coinSpacing, 0.9f);
            }
            float mid = (rowEnd + nextZ) * 0.5f;
            if (end - start > 4f && mid - _lastPowerUpZ >= _cfg.minPowerUpSpacing && Chance < _cfg.powerUpChancePerRow * 3f)
            {
                var data = PickPowerUp();
                var prefab = data != null && _obs != null ? _obs.GetPowerUpPrefab(data.type) : null;
                if (prefab != null)
                {
                    int lane = coinLane < 0 ? _rng.Next(3) : (coinLane + 1 + _rng.Next(2)) % 3;
                    var seg = SegmentAt(mid);
                    if (seg != null)
                    {
                        var po = _pool.Get("pu:" + data.type, () => Instantiate(prefab), seg.transform);
                        var p = po != null ? po.GetComponent<Pickup>() : null;
                        if (p != null)
                        {
                            p.ResetState();
                            p.baseY = 1.2f;
                            po.transform.localPosition = new Vector3(LaneX(lane), 1.2f, mid - seg.startZ);
                            po.transform.localRotation = Quaternion.identity;
                            seg.items.Add(po);
                            Pickups.Add(p);
                            _lastPowerUpZ = mid;
                        }
                    }
                }
            }
        }

        private PowerUpData PickPowerUp()
        {
            if (_db == null || _db.powerUps.Count == 0) return null;
            float total = 0f;
            foreach (var p in _db.powerUps) if (p != null) total += p.spawnWeight;
            float r = Range(0f, total);
            foreach (var p in _db.powerUps)
            {
                if (p == null) continue;
                r -= p.spawnWeight;
                if (r <= 0f) return p;
            }
            return _db.powerUps[0];
        }

        // ------------------------------------------------------------------ dynamic
        private void UpdateMovingObstacles(float playerZ, float dt)
        {
            if (_obs == null || dt <= 0f) return;
            for (int i = 0; i < Obstacles.Count; i++)
            {
                var o = Obstacles[i];
                if (o == null || !o.moving || o.destroyed) continue;
                float z = o.transform.position.z;
                if (!o.activated)
                {
                    if (z - playerZ < _obs.movingCarActivationDistance && z > playerZ)
                    {
                        o.activated = true;
                        MovingObstacleActivated?.Invoke(o);
                    }
                    continue;
                }
                if (z < playerZ - 30f) continue;
                var lp = o.transform.localPosition;
                o.transform.localPosition = new Vector3(lp.x, lp.y, lp.z - _obs.movingCarSpeed * dt);
            }
        }

        /// <summary>Spins coins, applies the magnet and reports collected pickups.</summary>
        public void UpdatePickups(Vector3 playerCenter, bool magnet, float magnetRadius, float dt, Action<Pickup> onCollect)
        {
            float spin = dt;
            float r2 = magnetRadius * magnetRadius;
            for (int i = 0; i < Pickups.Count; i++)
            {
                var p = Pickups[i];
                if (p == null || p.collected || !p.gameObject.activeInHierarchy) continue;
                var tr = p.transform;
                tr.Rotate(0f, p.spinSpeed * spin, 0f, Space.Self);
                Vector3 pos = tr.position;
                Vector3 delta = playerCenter - pos;
                if (p.kind == PickupKind.Coin && magnet && !p.attracted && delta.z > -magnetRadius && delta.z < 2f && delta.sqrMagnitude < r2 * 1.6f)
                    p.attracted = true;
                if (p.attracted)
                {
                    float speed = 26f + (magnet ? 10f : 0f);
                    tr.position = Vector3.MoveTowards(pos, playerCenter, speed * dt);
                    delta = playerCenter - tr.position;
                }
                else if (p.kind == PickupKind.PowerUp)
                {
                    var lp = tr.localPosition;
                    tr.localPosition = new Vector3(lp.x, p.baseY + Mathf.Sin(Time.time * 3f + lp.z) * 0.15f, lp.z);
                }
                if (Mathf.Abs(delta.z) < 0.9f && Mathf.Abs(delta.x) < 1.0f && Mathf.Abs(delta.y) < 1.25f)
                {
                    p.collected = true;
                    p.gameObject.SetActive(false);
                    onCollect?.Invoke(p);
                }
            }
        }
    }
}
