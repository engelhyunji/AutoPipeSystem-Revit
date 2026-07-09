const sceneEl = document.getElementById('scene');
const statusEl = document.getElementById('status');

let scene, camera, renderer, controls;
let gridSize = 20;
let cell = 2;
let obstacles = [];
let obstacleMeshes = [];
let pathMesh = null;
let startMarker = null;
let goalMarker = null;
let start = { x: 1, y: 1, z: 1 };
let goal = { x: 18, y: 18, z: 18 };

const dirs = [
  [1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0], [0, 0, 1], [0, 0, -1]
];

initScene();
setupUI();
resetWorld();
animate();

function initScene() {
  scene = new THREE.Scene();
  scene.background = new THREE.Color(0x08101d);

  camera = new THREE.PerspectiveCamera(60, innerWidth / innerHeight, 0.1, 2000);
  camera.position.set(45, 42, 55);

  renderer = new THREE.WebGLRenderer({ antialias: true });
  renderer.setSize(innerWidth, innerHeight);
  sceneEl.appendChild(renderer.domElement);

  controls = new THREE.OrbitControls(camera, renderer.domElement);
  controls.enableDamping = true;

  const light1 = new THREE.DirectionalLight(0xd6e8ff, 1.2);
  light1.position.set(30, 50, 25);
  const amb = new THREE.AmbientLight(0x7ea0ca, 0.5);
  scene.add(light1, amb);

  window.addEventListener('resize', () => {
    camera.aspect = innerWidth / innerHeight;
    camera.updateProjectionMatrix();
    renderer.setSize(innerWidth, innerHeight);
  });
}

function setupUI() {
  document.getElementById('resetBtn').onclick = resetWorld;
  document.getElementById('spawnBtn').onclick = () => {
    spawnObstacles(Number(document.getElementById('obstacleCount').value));
    drawObstacles();
  };
  document.getElementById('routeBtn').onclick = route;
  document.getElementById('randomEndpointsBtn').onclick = randomEndpoints;
}

function resetWorld() {
  gridSize = Number(document.getElementById('gridSize').value);
  clearSceneObjects();
  addGrid();
  spawnObstacles(Number(document.getElementById('obstacleCount').value));
  randomEndpoints();
  drawObstacles();
}

function clearSceneObjects() {
  [...obstacleMeshes, pathMesh, startMarker, goalMarker].forEach(m => {
    if (m) scene.remove(m);
  });
  obstacleMeshes = [];
  pathMesh = null;
  startMarker = null;
  goalMarker = null;

  const old = scene.getObjectByName('factoryGrid');
  if (old) scene.remove(old);
}

function addGrid() {
  const g = new THREE.Group();
  g.name = 'factoryGrid';
  const helper = new THREE.GridHelper(gridSize * cell, gridSize, 0x3a6ea8, 0x203d60);
  helper.position.set(gridSize, 0, gridSize);
  g.add(helper);

  const box = new THREE.Box3Helper(
    new THREE.Box3(new THREE.Vector3(0, 0, 0), new THREE.Vector3(gridSize * cell, gridSize * cell, gridSize * cell)),
    0x375a7f
  );
  g.add(box);
  scene.add(g);
}

function spawnObstacles(count) {
  obstacles = [];
  for (let i = 0; i < count; i++) {
    const sx = randInt(2, 5), sy = randInt(2, 5), sz = randInt(2, 5);
    const x = randInt(0, gridSize - sx - 1);
    const y = randInt(0, gridSize - sy - 1);
    const z = randInt(0, gridSize - sz - 1);
    obstacles.push({ min: { x, y, z }, max: { x: x + sx, y: y + sy, z: z + sz } });
  }
}

function drawObstacles() {
  obstacleMeshes.forEach(m => scene.remove(m));
  obstacleMeshes = obstacles.map(ob => {
    const size = new THREE.Vector3(
      (ob.max.x - ob.min.x) * cell,
      (ob.max.y - ob.min.y) * cell,
      (ob.max.z - ob.min.z) * cell
    );
    const geom = new THREE.BoxGeometry(size.x, size.y, size.z);
    const mat = new THREE.MeshPhongMaterial({ color: 0x7b3a3a, opacity: 0.7, transparent: true });
    const mesh = new THREE.Mesh(geom, mat);
    mesh.position.set(
      (ob.min.x + ob.max.x) * cell / 2,
      (ob.min.y + ob.max.y) * cell / 2,
      (ob.min.z + ob.max.z) * cell / 2
    );
    scene.add(mesh);
    return mesh;
  });
}

function randomEndpoints() {
  start = randomFreeCell();
  goal = randomFreeCell();
  while (sameCell(start, goal)) goal = randomFreeCell();
  drawEndpoints();
  statusEl.textContent = '시작/도착 재설정';
}

function drawEndpoints() {
  if (startMarker) scene.remove(startMarker);
  if (goalMarker) scene.remove(goalMarker);
  startMarker = new THREE.Mesh(new THREE.SphereGeometry(0.75), new THREE.MeshBasicMaterial({ color: 0x22ff55 }));
  goalMarker = new THREE.Mesh(new THREE.SphereGeometry(0.75), new THREE.MeshBasicMaterial({ color: 0xff3344 }));
  startMarker.position.copy(toWorld(start));
  goalMarker.position.copy(toWorld(goal));
  scene.add(startMarker, goalMarker);
}

function route() {
  const stepCost = Number(document.getElementById('stepCost').value);
  const turnCost = Number(document.getElementById('turnCost').value);
  const clearanceCost = Number(document.getElementById('clearanceCost').value);

  const t0 = performance.now();
  const path = aStar(start, goal, { stepCost, turnCost, clearanceCost });
  const dt = (performance.now() - t0).toFixed(1);

  if (!path) {
    statusEl.textContent = `경로 실패 (${dt}ms)`;
    if (pathMesh) scene.remove(pathMesh);
    return;
  }

  drawPath(path);
  statusEl.textContent = `경로 길이 ${path.length} / ${dt}ms`;
}

function aStar(s, g, weights) {
  const open = new Map();
  const pq = [];
  const closed = new Set();

  const k0 = key(s, null);
  open.set(k0, { pos: s, prevDir: null, g: 0, f: manhattan(s, g), parent: null });
  pq.push(open.get(k0));

  while (pq.length) {
    pq.sort((a, b) => a.f - b.f);
    const cur = pq.shift();
    const ck = key(cur.pos, cur.prevDir);
    if (closed.has(ck)) continue;
    closed.add(ck);

    if (sameCell(cur.pos, g)) return reconstruct(cur);

    for (const d of dirs) {
      const np = { x: cur.pos.x + d[0], y: cur.pos.y + d[1], z: cur.pos.z + d[2] };
      if (!inBounds(np) || cellBlocked(np)) continue;

      // 내적(dot)으로 진행 방향 변화량(꺾임) 계산
      let bendPenalty = 0;
      if (cur.prevDir) {
        const dot = cur.prevDir[0] * d[0] + cur.prevDir[1] * d[1] + cur.prevDir[2] * d[2];
        bendPenalty = dot === 1 ? 0 : 1;
      }

      // 외적(cross) 크기를 사용해 세그먼트가 장애물 면과 예각 교차하는지 검사
      if (segmentCollides(cur.pos, np)) continue;

      const nearPenalty = clearance(np) * weights.clearanceCost;
      const ng = cur.g + weights.stepCost + bendPenalty * weights.turnCost + nearPenalty;
      const nk = key(np, d);
      const nf = ng + manhattan(np, g);

      const old = open.get(nk);
      if (!old || ng < old.g) {
        const node = { pos: np, prevDir: d, g: ng, f: nf, parent: cur };
        open.set(nk, node);
        pq.push(node);
      }
    }
  }
  return null;
}

function segmentCollides(a, b) {
  const aw = toWorld(a), bw = toWorld(b);
  const dir = bw.clone().sub(aw);

  for (const ob of obstacles) {
    const boxMin = new THREE.Vector3(ob.min.x * cell, ob.min.y * cell, ob.min.z * cell);
    const boxMax = new THREE.Vector3(ob.max.x * cell, ob.max.y * cell, ob.max.z * cell);
    const c = boxMin.clone().add(boxMax).multiplyScalar(0.5);

    const ac = c.clone().sub(aw);
    const t = ac.dot(dir) / Math.max(dir.lengthSq(), 1e-6);
    const proj = aw.clone().add(dir.clone().multiplyScalar(Math.min(1, Math.max(0, t))));

    const normalHint = dir.clone().cross(ac);
    const dist = proj.distanceTo(c) + normalHint.length() * 0.0001;
    const rad = boxMax.clone().sub(boxMin).length() * 0.35;

    if (dist < rad) return true;
  }
  return false;
}

function clearance(p) {
  let minD = 999;
  for (const ob of obstacles) {
    const dx = Math.max(ob.min.x - p.x, 0, p.x - ob.max.x);
    const dy = Math.max(ob.min.y - p.y, 0, p.y - ob.max.y);
    const dz = Math.max(ob.min.z - p.z, 0, p.z - ob.max.z);
    minD = Math.min(minD, Math.sqrt(dx * dx + dy * dy + dz * dz));
  }
  return minD < 3 ? (3 - minD) : 0;
}

function drawPath(path) {
  if (pathMesh) scene.remove(pathMesh);
  const points = path.map(toWorld);
  const curve = new THREE.CatmullRomCurve3(points);
  const tube = new THREE.TubeGeometry(curve, Math.max(10, path.length * 2), 0.45, 12, false);
  const mat = new THREE.MeshPhongMaterial({ color: 0x33a8ff });
  pathMesh = new THREE.Mesh(tube, mat);
  scene.add(pathMesh);
}

function randomFreeCell() {
  for (let i = 0; i < 1000; i++) {
    const p = { x: randInt(1, gridSize - 2), y: randInt(1, gridSize - 2), z: randInt(1, gridSize - 2) };
    if (!cellBlocked(p)) return p;
  }
  return { x: 1, y: 1, z: 1 };
}

function cellBlocked(p) {
  return obstacles.some(ob => (
    p.x >= ob.min.x && p.x <= ob.max.x &&
    p.y >= ob.min.y && p.y <= ob.max.y &&
    p.z >= ob.min.z && p.z <= ob.max.z
  ));
}

function inBounds(p) {
  return p.x >= 0 && p.y >= 0 && p.z >= 0 && p.x < gridSize && p.y < gridSize && p.z < gridSize;
}

function key(p, d) { return `${p.x},${p.y},${p.z}|${d ? d.join(',') : 'n'}`; }
function manhattan(a, b) { return Math.abs(a.x - b.x) + Math.abs(a.y - b.y) + Math.abs(a.z - b.z); }
function sameCell(a, b) { return a.x === b.x && a.y === b.y && a.z === b.z; }
function randInt(min, max) { return Math.floor(Math.random() * (max - min + 1)) + min; }
function toWorld(p) { return new THREE.Vector3(p.x * cell, p.y * cell, p.z * cell); }
function reconstruct(n) {
  const out = [];
  let c = n;
  while (c) {
    out.push(c.pos);
    c = c.parent;
  }
  return out.reverse();
}

function animate() {
  requestAnimationFrame(animate);
  controls.update();
  renderer.render(scene, camera);
}
