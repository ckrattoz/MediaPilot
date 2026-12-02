/*
  The theme of the legal pages of MediaPilot.

  The visitor picks one of three choices: auto follows the theme of the
  system, light and dark are manual. The choice is remembered, and the pages
  take the same attribute as the landing page, so the theme is the same in
  every page of the site.
*/
(function () {
  var root = document.documentElement;
  var button = document.getElementById('theme-switch');
  var menu = document.getElementById('theme-menu');
  var items = document.querySelectorAll('.theme-menu-item');
  var media = window.matchMedia ? window.matchMedia('(prefers-color-scheme: dark)') : null;

  var choice = root.getAttribute('data-theme-choice') || 'auto';

  function effective(value) {
    if (value !== 'auto') { return value; }
    return media && media.matches ? 'dark' : 'light';
  }

  /*
    The name of a choice is written in the page itself, so this script does
    not have to know the language of the visitor. A choice that depends on the
    theme carries the two names it has.
  */
  function labelOf(item, theme) {
    var variant = item.getAttribute(theme === 'dark' ? 'data-label-dark' : 'data-label-light');
    return variant || item.getAttribute('data-label') || '';
  }

  function apply() {
    var theme = effective(choice);
    root.setAttribute('data-theme', theme);
    root.setAttribute('data-theme-choice', choice);

    var label = '';
    for (var i = 0; i < items.length; i++) {
      var active = items[i].getAttribute('data-theme-choice') === choice;
      items[i].setAttribute('aria-checked', active ? 'true' : 'false');
      items[i].classList.toggle('active', active);
      if (active) { label = labelOf(items[i], theme); }
    }

    var prefix = button.getAttribute('data-title-prefix') || '';
    button.title = prefix + label;
    button.setAttribute('aria-label', prefix + label + '. ' + button.getAttribute('data-title-action'));
  }

  function setMenu(open) {
    menu.hidden = !open;
    button.setAttribute('aria-expanded', open ? 'true' : 'false');

    if (open) {
      for (var i = 0; i < items.length; i++) {
        if (items[i].classList.contains('active')) { items[i].focus(); return; }
      }
    }
  }

  apply();

  button.addEventListener('click', function (event) {
    event.stopPropagation();
    setMenu(menu.hidden);
  });

  for (var i = 0; i < items.length; i++) {
    items[i].addEventListener('click', function () {
      choice = this.getAttribute('data-theme-choice');
      try {
        window.localStorage.setItem('mediapilot-theme', choice);
      } catch (error) {
        /* Without storage the choice only lasts while the page is open. */
      }
      apply();
      setMenu(false);
      button.focus();
    });
  }

  document.addEventListener('click', function (event) {
    if (!menu.hidden && !menu.contains(event.target)) { setMenu(false); }
  });

  document.addEventListener('keydown', function (event) {
    if (menu.hidden) { return; }

    if (event.key === 'Escape') {
      setMenu(false);
      button.focus();
      return;
    }

    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      var at = -1;
      for (var i = 0; i < items.length; i++) {
        if (items[i] === document.activeElement) { at = i; }
      }
      var step = event.key === 'ArrowDown' ? 1 : -1;
      items[(at + step + items.length) % items.length].focus();
      event.preventDefault();
    }
  });

  /* When the system changes its theme, the page follows it, but only if the
     visitor never picked a theme by hand. */
  if (media) {
    var onChange = function () {
      if (choice === 'auto') { apply(); }
    };
    if (media.addEventListener) {
      media.addEventListener('change', onChange);
    } else if (media.addListener) {
      media.addListener(onChange);
    }
  }
})();
