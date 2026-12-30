// 美术源文件变更后手动执行。仅导出时需要 Node.js 和 sharp，构建 Mod 直接使用已生成的资源。
const fs = require('node:fs')
const path = require('node:path')
const sharp = require('sharp')
const name = 'urg_chamber'
const directory = path.join(__dirname, '..', 'anim', 'assets', name)
const template = fs.readFileSync(path.join(__dirname, 'chamber.svg'), 'utf8')
const cycle = Array.from({length: 16}, (_, i) => i + 2)
const clips = {
  place: [1], ui: [1], off: [0], on: [1], idle: [1],
  working_pre: [1, 2, 3], working_loop: cycle, working_pst: [17, 2, 1],
  working: cycle, pre: [1, 2, 3], loop: cycle, pst: [17, 2, 1]
}

function draw(index) {
  const phase = (index - 2) * 2 * Math.PI / cycle.length
  const active = index >= 2
  const pulse = active ? (1 + Math.sin(phase)) / 2 : 0
  const lift = active ? -9 * Math.sin(phase) : index === 0 ? 9 : 0
  return template
    .replace('id="core"', `id="core" opacity="${index ? 1 : 0.48}" transform="translate(0 ${lift})"`)
    .replace('id="field"', `id="field" opacity="${index ? 0.42 + 0.58 * pulse : 0}"`)
    .replace('id="spark"', `id="spark" opacity="${active ? 1 - pulse * 0.9 : 0}" transform="translate(0 ${-lift})"`)
    .replace('#65ffcb', index ? active ? '#baffde' : '#4bc3ae' : '#ff8556')
}

// KAnim 的符号和片段名称使用不区分大小写的 32 位 ID。
function id(key) {
  let value = 0
  for (const c of key.toLowerCase()) value = (Math.imul(value, 65599) + c.charCodeAt(0)) | 0
  return value
}

function writer(magic) {
  const chunks = [Buffer.from(magic)]
  function numbers(method, values) {
    const buffer = Buffer.alloc(values.length * 4)
    values.forEach((n, i) => buffer[method](n, i * 4))
    chunks.push(buffer)
  }
  const int = (...values) => numbers('writeInt32LE', values)
  const float = (...values) => numbers('writeFloatLE', values)
  function string(key) {
    int(Buffer.byteLength(key))
    chunks.push(Buffer.from(key))
  }
  function finish(keys, suffix) {
    int(keys.length)
    for (const key of keys) {
      int(id(key))
      string(key)
    }
    fs.writeFileSync(path.join(directory, name + suffix), Buffer.concat(chunks))
  }
  return {int, float, string, finish}
}

// 每帧四周留透明边，避免纹理采样串色。菜单与放置预览复用静态帧。
const tiles = [0, 1, ...cycle].map(i => ({left: i % 6 * 128 + 4, top: Math.floor(i / 6) * 256 + 8}))
const size = 1024
const symbols = {chamber: tiles, ui: [tiles[1]], place: [tiles[1]]}

function build() {
  const b = writer('BILD')
  b.int(10, Object.keys(symbols).length, tiles.length + 2)
  b.string(name)
  for (const [key, frames] of Object.entries(symbols)) {
    b.int(id(key), id(key), 0, 0, frames.length)
    frames.forEach(({left, top}, i) => {
      b.int(i, 1, 0)
      b.float(0, 0, 200, 400, left / size, top / size, (left + 120) / size, (top + 240) / size)
    })
  }
  b.finish(Object.keys(symbols), '_build.bytes')
}

function animate() {
  const a = writer('ANIM')
  const count = Object.values(clips).flat().length
  a.int(5, count, count, Object.keys(clips).length)
  for (const [clip, frames] of Object.entries(clips)) {
    const key = clip === 'place' || clip === 'ui' ? clip : 'chamber'
    a.string(clip)
    a.int(id(clip))
    a.float(12)
    a.int(frames.length)
    for (const frame of frames) {
      // 世界坐标以建筑底部为锚点，菜单图标居中。
      const y = clip === 'ui' ? 0 : -200
      a.float(0, y, 200, 400)
      a.int(1, id(key), key === 'chamber' ? frame : 0, id(key), 0)
      a.float(1, 1, 1, 1, 1, 0, 0, 1, 0, y, 0)
    }
  }
  a.int(1)
  a.finish([...new Set([...Object.keys(symbols), ...Object.keys(clips)])], '_anim.bytes')
}

async function exportArt() {
  fs.mkdirSync(directory, {recursive: true})
  const frames = await Promise.all(tiles.map(async (tile, index) => ({
    ...tile, input: await sharp(Buffer.from(draw(index)), {density: 144}).resize(120, 240).png().toBuffer()
  })))
  await sharp({create: {width: size, height: size, channels: 4, background: '#00000000'}})
    .composite(frames).png().toFile(path.join(directory, name + '.png'))
  build()
  animate()
}

exportArt()
