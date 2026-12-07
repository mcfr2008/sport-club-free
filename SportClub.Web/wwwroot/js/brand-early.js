// The venue's colour (A52) before anything is drawn: the --brand-* values components/brand.js
// worked out on an earlier page, from sessionStorage. A plain script, loaded without defer after
// site.css, so pages after the first don't flash the default blue and fade to the venue's.
(function () {
  try {
    var values = JSON.parse(sessionStorage.getItem('sportclub.brand') || '{}');
    for (var name in values) document.documentElement.style.setProperty(name, values[name]);
  } catch (e) {
    // Storage refused: js/components/brand.js sets the colour once the venue is read.
  }
})();
