const fs = require('node:fs')
const path = require('node:path')

// KAnim 的符号和片段名称使用不区分大小写的 32 位 ID。
function id(key) {
  let value = 0
  for (const c of key.toLowerCase()) value = (Math.imul(value, 65599) + c.charCodeAt(0)) | 0
  return value
}

function writer(magic, directory, name) {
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

// 每个建筑独立使用一张图集，菜单和放置预览都复用待机帧。
module.exports = async function exportKanim({sharp, directory, name, symbol, clips, draw, tiles, size,
  width, height, pixelWidth, pixelHeight}) {
  const symbols = {[symbol]: tiles, ui: [tiles[1]], place: [tiles[1]]}
  function build() {
    const b = writer('BILD', directory, name)
    b.int(10, Object.keys(symbols).length, tiles.length + 2)
    b.string(name)
    for (const [key, frames] of Object.entries(symbols)) {
      b.int(id(key), id(key), 0, 0, frames.length)
      frames.forEach(({left, top}, i) => {
        b.int(i, 1, 0)
        b.float(0, 0, width, height, left / size, top / size, (left + pixelWidth) / size, (top + pixelHeight) / size)
      })
    }
    b.finish(Object.keys(symbols), '_build.bytes')
  }

  function animate() {
    const a = writer('ANIM', directory, name)
    const count = Object.values(clips).flat().length
    a.int(5, count, count, Object.keys(clips).length)
    for (const [clip, frames] of Object.entries(clips)) {
      const key = clip === 'place' || clip === 'ui' ? clip : symbol
      a.string(clip)
      a.int(id(clip))
      a.float(12)
      a.int(frames.length)
      for (const frame of frames) {
        // 世界坐标以建筑底部为锚点，菜单图标居中。
        const y = clip === 'ui' ? 0 : -height / 2
        a.float(0, y, width, height)
        a.int(1, id(key), key === symbol ? frame : 0, id(key), 0)
        a.float(1, 1, 1, 1, 1, 0, 0, 1, 0, y, 0)
      }
    }
    a.int(1)
    a.finish([...new Set([...Object.keys(symbols), ...Object.keys(clips)])], '_anim.bytes')
  }

  fs.mkdirSync(directory, {recursive: true})
  const frames = await Promise.all(tiles.map(async (tile, index) => ({
    ...tile, input: await sharp(Buffer.from(draw(index)), {density: 144}).resize(pixelWidth, pixelHeight).png().toBuffer()
  })))
  await sharp({create: {width: size, height: size, channels: 4, background: '#00000000'}})
    .composite(frames).png().toFile(path.join(directory, name + '.png'))
  build()
  animate()
}
