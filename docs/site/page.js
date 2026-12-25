{
  const root = document.documentElement
  const picture = document.getElementById('picture')
  const looks = [...document.querySelectorAll('#looks button')]
  const switches = [...document.querySelectorAll('[role=switch]')]
  const code = document.getElementById('code')
  const count = document.getElementById('count')
  const copy = document.getElementById('copy')
  const letters = '0123456789ABCDEFGHJKMNPQRSTVWXYZ'

  const wear = look => {
    root.dataset.look = look
    picture.src = `site/${look}.webp`
    for (const button of looks) button.setAttribute('aria-pressed', button.dataset.id === look)
  }

  const hash = async bytes => new Uint8Array(await crypto.subtle.digest('SHA-256', bytes))

  const write = bytes => {
    const bits = [...bytes].map(part => part.toString(2).padStart(8, '0')).join('')
    return bits.match(/.{1,5}/g).map(part => letters[parseInt(part.padEnd(5, '0'), 2)]).join('')
  }

  const show = async () => {
    const keys = switches.filter(item => item.getAttribute('aria-checked') === 'true').map(item => item.dataset.key)
    const hashes = await Promise.all(keys.map(key => hash(new TextEncoder().encode(key))))
    const ids = hashes.map(item => item[0] << 16 | item[1] << 8 | item[2]).sort((a, b) => a - b)
    const body = Uint8Array.from(ids.flatMap(id => [id >> 16, id >> 8 & 255, id & 255]))
    const check = await hash(body)
    code.textContent = ids.length ? 'ENCORE-' + write([...body, check[0], check[1]]) : 'Turn on a switch to get a code'
    count.textContent = ids.length === 1 ? '1 switch in this code' : `${ids.length} switches in this code`
    copy.disabled = !ids.length
    copy.textContent = 'Copy code'
  }

  for (const button of looks) button.addEventListener('click', () => wear(button.dataset.id))
  for (const item of switches) item.addEventListener('click', () => {
    item.setAttribute('aria-checked', item.getAttribute('aria-checked') !== 'true')
    show()
  })
  copy.addEventListener('click', async () => {
    try {
      await navigator.clipboard.writeText(code.textContent)
      copy.textContent = 'Copied'
    } catch {
      getSelection().selectAllChildren(code)
      copy.textContent = 'Press Ctrl+C to copy'
    }
  })

  wear(root.dataset.look)
  show()
}
