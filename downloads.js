(() => {
  const repo = 'bhav1shyax/steriodeck'
  const base = 'https://github.com/' + repo
  const links = [...document.querySelectorAll('#download a')]
  const newer = (version, current) => version.localeCompare(current, 'en', {numeric:true}) > 0
  const assets = release => new Map(release.assets.filter(a => a.state === 'uploaded' && a.size > 0 &&
    a.browser_download_url === base + '/releases/download/' + release.tag_name + '/' + a.name
  ).map(a => [a.name, a]))
  function setFile(link, asset) {
    link.href = asset.browser_download_url
    const size = link.querySelector('small')
    if (size) size.textContent = size.textContent.split(' · ')[0] + ' · ' + (asset.size / 1e6).toFixed(asset.size < 1e7 ? 1 : 0) + ' MB'
  }
  function refresh(releases) {
    let win = '0.10.0', linux = '0.8.1'
    const windows = links.filter(a => a.href.includes('/download/v' + win + '/'))
    const linuxLink = links.find(a => a.href.endsWith('-Linux.tar.gz'))
    const winNotes = links.find(a => a.href.endsWith('/tag/v' + win))
    const linuxNotes = links.find(a => a.href.endsWith('/tag/v' + linux + '-linux-beta'))
    const guide = links.find(a => a.href.endsWith('/linux/README.md'))
    for (const release of releases) {
      if (release.draft || !release.published_at) continue
      const match = /^v(\d+\.\d+\.\d+)(-linux-beta)?$/.exec(release.tag_name)
      if (!match || (release.prerelease && !match[2])) continue
      const version = match[1]
      const files = assets(release)
      const archive = files.get('Steriodeck-' + version + '-Linux.tar.gz')
      if (archive && newer(version, linux)) {
        linux = version
        setFile(linuxLink, archive)
        linuxNotes.href = base + '/releases/tag/' + release.tag_name
        guide.href = base + '/blob/' + release.tag_name + '/linux/README.md'
      }
      if (match[2] || !newer(version, win)) continue
      const next = windows.map(a => files.get(a.href.split('/').pop().replace('Steriodeck-' + win + '-', 'Steriodeck-' + version + '-')))
      if (!next.every(Boolean)) continue
      windows.forEach((a,i) => setFile(a, next[i]))
      winNotes.href = base + '/releases/tag/' + release.tag_name
      win = version
    }
    document.getElementById('versions').textContent = 'WINDOWS ' + win + ' · LINUX ' + linux + ' BETA'
    document.getElementById('platforms').textContent = 'Windows ' + win + ' installers and Linux ' + linux + ' beta'
  }
  fetch('https://api.github.com/repos/' + repo + '/releases?per_page=30', {referrerPolicy:'no-referrer'})
    .then(r => r.ok ? r.json() : [])
    .then(refresh)
    .catch(() => {})
})()
