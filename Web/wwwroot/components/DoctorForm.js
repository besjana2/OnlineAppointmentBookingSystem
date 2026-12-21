import { $ } from '../shared/dom.js'

export const template = /* HTML */ `
  <dialog id="profile" aria-labelledby="profileTitle">
    <form id="doctorForm">
      <div class="row">
        <h2 id="profileTitle">Shto mjek</h2>
        <button type="button" id="profileClose" aria-label="Mbyll">×</button>
      </div>
      <p id="profileHelp"></p>
      <label
        >Emri dhe mbiemri<input
          id="fullName"
          required
          maxlength="70"
          placeholder="Elira Krasniqi"
          autocomplete="off"
      /></label>
      <label
        >Specializimi<input
          id="specialty"
          required
          maxlength="60"
          placeholder="Kardiologji"
      /></label>
      <label
        >Emri i përdoruesit<input
          id="account"
          required
          maxlength="32"
          placeholder="@elira"
          autocomplete="off"
          autocapitalize="none"
      /></label>
      <label id="passwordLabel"
        >Fjalëkalimi fillestar<input
          id="initial"
          type="password"
          autocomplete="new-password"
          required
          minlength="8"
          maxlength="128"
          placeholder="Së paku 8 karaktere"
      /></label>
      <label id="acceptLabel"
        ><input type="checkbox" id="accepting" />Pranon rezervime të reja</label
      >
      <p id="profileError" role="alert"></p>
      <div class="row">
        <button type="button" id="profileBack">Kthehu</button
        ><button class="primary" id="saveDoctor">Krijo llogarinë</button>
      </div>
    </form>
  </dialog>
`

export function bindDoctorForm(api, load) {
  function editDoctor(item) {
    const editing = !!item
    $('profileTitle').textContent = editing ? 'Profili i mjekut' : 'Shto mjek'
    $('profileHelp').textContent = editing
      ? 'Pezullimi i rezervimeve të reja i ruan vizitat ekzistuese.'
      : 'Orari krijohet automatikisht për ditët e punës gjatë 14 ditëve të ardhshme.'
    $('doctorForm').reset()
    $('profileError').textContent = ''
    $('fullName').value = item?.display || ''
    $('account').value = item?.username || ''
    $('specialty').value = item?.specialty || ''
    $('accepting').checked = item?.accepting ?? true
    $('account').disabled =
      $('fullName').disabled =
      $('initial').disabled =
        editing
    $('passwordLabel').style.display = editing ? 'none' : 'block'
    $('acceptLabel').style.display = editing ? 'block' : 'none'
    $('saveDoctor').textContent = editing
      ? 'Ruaj ndryshimet'
      : 'Krijo llogarinë'
    $('profile').showModal()
    $(editing ? 'specialty' : 'fullName').focus()
  }
  $('addDoctor').onclick = () => editDoctor(null)
  $('profileBack').onclick = $('profileClose').onclick = () =>
    $('profile').close()
  $('profile').onclose = () => {
    $('initial').value = ''
  }
  $('doctorForm').onsubmit = async (e) => {
    e.preventDefault()
    if ($('saveDoctor').disabled) return
    const editing = $('account').disabled
    const name = '@' + $('account').value.trim().replace(/^@/, '').toLowerCase()
    const data = {
      name,
      display: $('fullName').value,
      specialty: $('specialty').value,
      accepting: $('accepting').checked,
    }
    if (!editing) data.pass = $('initial').value
    $('saveDoctor').disabled = true
    try {
      await api(editing ? 'updateDoctor' : 'createDoctor', data)
      $('profile').close()
      $('msg').textContent = editing
        ? 'Profili u përditësua.'
        : 'Llogaria ' + name + ' dhe orari u krijuan.'
      await load().catch((err) => ($('msg').textContent = err.message))
    } catch (err) {
      $('profileError').textContent = err.message
    } finally {
      $('saveDoctor').disabled = false
    }
  }
  return editDoctor
}
