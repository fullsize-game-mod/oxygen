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

// 每帧四周留透明边，避免纹理采样串色。菜单与放置预览复用静态帧。
const tiles = [0, 1, ...cycle].map(i => ({left: i % 6 * 128 + 4, top: Math.floor(i / 6) * 256 + 8}))
const size = 1024
const exportKanim = require('../../Shared/exportKanim.cjs')
exportKanim({sharp, directory, name, symbol: 'chamber', clips, draw, tiles, size,
  width: 200, height: 400, pixelWidth: 120, pixelHeight: 240})
