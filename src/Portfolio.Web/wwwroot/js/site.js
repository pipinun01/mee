(function(){
  var d=document,root=d.documentElement;
  var still=matchMedia('(prefers-reduced-motion: reduce)');
  function $(s,c){return (c||d).querySelector(s)}
  function $$(s,c){return Array.prototype.slice.call((c||d).querySelectorAll(s))}
  function load(k){try{return localStorage.getItem(k)}catch(e){return null}}
  function save(k,v){try{localStorage.setItem(k,v)}catch(e){}}
  function el(tag,cls,text){var n=d.createElement(tag);if(cls)n.className=cls;if(text!==undefined)n.textContent=text;return n}

  /* Блоки текста кейса получают появление здесь, а не в разметке: без скрипта они просто видны */
  if(!still.matches){
    $$('.prose section>h2').forEach(function(n){n.dataset.reveal='mask'});
    $$('.prose section>p,.prose .steps li,.prose pre,.prose table').forEach(function(n){if(!n.dataset.reveal)n.dataset.reveal='up'});
    $$('.prose blockquote,.about-text .lead').forEach(function(n){n.setAttribute('data-fill','')});
  }

  /* Заголовки делятся на слова: каждое слово выезжает из-под своей маски */
  function split(h){
    var i=0;
    $$('[data-ru]',h).forEach(function(n){
      var words=n.textContent.split(/\s+/).filter(Boolean);
      n.textContent='';n.classList.add('split');
      words.forEach(function(word){
        var w=el('span','w');w.style.setProperty('--w',i++);
        w.appendChild(el('span','',word));n.appendChild(w);n.appendChild(d.createTextNode(' '));
      });
    });
  }
  /* Всё, что строится поверх текста, собирается заново после каждой смены языка */
  function dress(){
    $$('[data-split]').forEach(split);
    if(still.matches)return;
    /* Пункт меню: при наведении надпись прокручивается вверх, снизу приходит такая же */
    $$('.nav a[data-ru]').forEach(function(a){
      var t=a.textContent,r=el('span','roll'),copy=el('span','',t);
      copy.setAttribute('aria-hidden','true');
      r.appendChild(el('span','',t));r.appendChild(copy);
      a.textContent='';a.appendChild(r);
    });
    /* Текст, который проявляется по словам вслед за прокруткой */
    $$('[data-fill]').forEach(function(n){
      var words=n.textContent.split(/\s+/).filter(Boolean);
      n.textContent='';
      words.forEach(function(word,i){
        n.appendChild(el('span','fw',word));
        if(i<words.length-1)n.appendChild(d.createTextNode(' '));
      });
      n._fw=$$('.fw',n);
    });
  }

  /* Язык: тексты лежат в data-uz, data-ru и data-en */
  var LANGS=['uz','ru','en'];
  /* Подписи, которые создаёт сам скрипт */
  var T={
    uz:{close:'Yopish',dark:'Tungi mavzuni yoqish',light:'Kunduzgi mavzuni yoqish'},
    ru:{close:'Закрыть',dark:'Включить тёмную тему',light:'Включить светлую тему'},
    en:{close:'Close',dark:'Switch to dark theme',light:'Switch to light theme'}
  };
  var lang='ru';
  function setLang(next,animate){
    lang=next;root.lang=lang;save('pf-lang',lang);
    $$('.lang [data-l]').forEach(function(b){var on=b.dataset.l===lang;b.classList.toggle('on',on);b.setAttribute('aria-pressed',on?'true':'false')});
    syncTheme();
    function swap(){
      $$('[data-ru]').forEach(function(n){if(n.dataset[lang]!==undefined)n.textContent=n.dataset[lang]});
      dress();
      if(animate)$$('[data-split]').forEach(function(h){h.classList.add('pre');void h.offsetWidth;h.classList.remove('pre')});
      if(animate){root.classList.add('swapped');clearTimeout(setLang._t);setLang._t=setTimeout(function(){root.classList.remove('swapped')},400)}
      root.classList.remove('swapping');
      /* Тексты другой длины сдвигают блоки: проверяем заново, что попало на экран */
      if(animate)check();
    }
    if(animate&&!still.matches){root.classList.add('swapping');setTimeout(swap,260)}else swap();
  }
  setLang(LANGS.indexOf(load('pf-lang'))>=0?load('pf-lang'):'ru',false);
  $$('.lang [data-l]').forEach(function(b){b.addEventListener('click',function(){if(b.dataset.l!==lang)setLang(b.dataset.l,true)})});

  /* Кадр может не прийти, если страница не на экране: тогда шаг делает таймер */
  function frame(f){
    var done=false;function go(){if(!done){done=true;f(performance.now())}}
    requestAnimationFrame(go);setTimeout(go,60);
  }
  /* Счётчик-барабан: у каждой цифры свой столбец, столбцы докручиваются по очереди. В конце остаётся обычный текст */
  function roll(n,to,delay,run){
    var dur=+(n.dataset.dur||1100),digits=String(to).split(''),strips=[];
    n.textContent='';
    digits.forEach(function(ch,k){
      var last=+ch+10*k,od=el('span','od'),strip=el('span');
      for(var j=0;j<=last;j++)strip.appendChild(el('i','',j%10));
      strip.style.transitionDuration=dur+'ms';strip.style.transitionDelay=(delay+k*90)+'ms';
      od.setAttribute('aria-hidden','true');od.appendChild(strip);n.appendChild(od);strips.push([strip,last]);
    });
    void n.offsetWidth;
    strips.forEach(function(s){s[0].style.translate='0 -'+(s[1]/(s[1]+1)*100)+'%'});
    setTimeout(function(){if(n._run===run)n.textContent=to},delay+dur+digits.length*90+60);
  }
  function count(n,delay){
    var to=+n.dataset.count,from=n.dataset.from,dur=+(n.dataset.dur||800),run=(n._run||0)+1;
    n._run=run;
    if(still.matches){n.textContent=to;return}
    if(from===undefined){roll(n,to,delay,run);return}
    from=+from;n.textContent=from;
    setTimeout(function(){
      var t0=performance.now();
      (function step(now){
        if(n._run!==run)return;
        var p=Math.min(1,(now-t0)/dur),e=1-Math.pow(1-p,3);
        n.textContent=Math.round(from+(to-from)*e);
        if(p<1)frame(step);
      })(t0);
    },delay);
  }

  function show(n){
    if(n.classList.contains('is-in'))return;
    n.classList.add('is-in');
    $$('[data-count]',n).forEach(function(c){count(c,350+(+c.dataset.delay||0))});
    if(n.dataset.settle)n._settle=setTimeout(function(){n.classList.add('is-settled')},still.matches?0:+n.dataset.settle);
  }

  /* Что видно на экране, проверяется напрямую по положению блоков */
  var header=$('.site'),progress=null;
  /* На странице кейса в шапке растёт линия: сколько текста уже прочитано */
  if(header&&$('.prose')&&!still.matches){progress=el('span','progress');progress.setAttribute('aria-hidden','true');header.appendChild(progress)}
  var spies=$$('a[data-spy]').map(function(a){return {a:a,t:d.getElementById(a.hash.slice(1))}}).filter(function(s){return s.t});
  function check(){
    var h=innerHeight,max=root.scrollHeight-h,end=scrollY>=max-2;
    if(header)header.classList.toggle('is-scrolled',scrollY>8);
    if(progress)progress.style.setProperty('--p',max>0?Math.min(1,scrollY/max).toFixed(4):0);
    if(root.classList.contains('ready'))$$('[data-reveal]').forEach(function(n){
      var r=n.getBoundingClientRect();
      if(r.top<(n.dataset.reveal==='now'?h:h*.86)&&r.bottom>0)show(n);
    });
    $$('[data-fill]').forEach(function(n){
      var ws=n._fw;if(!ws)return;
      var p=end?1:Math.max(0,Math.min(1,(h*.9-n.getBoundingClientRect().top)/(h*.5))),lit=Math.round(p*ws.length);
      ws.forEach(function(w,i){w.classList.toggle('on',i<lit)});
    });
    spies.forEach(function(s){
      var r=s.t.getBoundingClientRect();
      if(r.top<h*.45&&r.bottom>h*.45)s.a.setAttribute('aria-current','true');else s.a.removeAttribute('aria-current');
    });
  }
  addEventListener('scroll',check,{passive:true});
  addEventListener('resize',check);
  /* Шрифты и картинки после загрузки тоже сдвигают блоки */
  addEventListener('load',check);
  if(d.fonts&&d.fonts.ready)d.fonts.ready.then(check);
  d.addEventListener('focusin',function(e){var r=e.target.closest&&e.target.closest('[data-reveal]');if(r)show(r)});

  function enter(){
    root.classList.add('ready');
    $$('[data-enter] [data-count]').forEach(function(n){count(n,450)});
    check();
  }
  check();
  void root.offsetWidth;
  setTimeout(enter,40);

  /* Переход на другую страницу сайта: текущая приподнимается и гаснет, новая начинается со своего появления */
  d.addEventListener('click',function(e){
    var a=e.target.closest&&e.target.closest('a[href]');
    if(!a||still.matches||e.defaultPrevented||e.button||e.metaKey||e.ctrlKey||e.shiftKey||e.altKey||a.target||a.hasAttribute('download'))return;
    var here=location.pathname,there=a.pathname;
    if(a.protocol!==location.protocol||a.host!==location.host||there===here||/^\/(cv|files|api)(\/|$)/.test(there)||/\.[a-z0-9]+$/i.test(there))return;
    e.preventDefault();
    root.classList.add('leaving');
    setTimeout(function(){location.href=a.href},240);
  });
  /* Возврат кнопкой «назад» показывает страницу из памяти: снимаем состояние ухода */
  addEventListener('pageshow',function(e){if(e.persisted)root.classList.remove('leaving')});

  /* Тема: по умолчанию как на устройстве, выбор запоминается */
  var themeBtn=$('.theme');
  function theme(){return root.dataset.theme||(matchMedia('(prefers-color-scheme: dark)').matches?'dark':'light')}
  function syncTheme(){
    var dark=theme()==='dark';
    if(!themeBtn)return;
    themeBtn.classList.toggle('is-dark',dark);
    themeBtn.setAttribute('aria-label',dark?T[lang].light:T[lang].dark);
  }
  if(themeBtn)themeBtn.addEventListener('click',function(){
    function apply(){
      root.dataset.theme=theme()==='dark'?'light':'dark';
      save('pf-theme',root.dataset.theme);
      syncTheme();
    }
    if(!d.startViewTransition||still.matches){apply();return}
    /* Новая тема раскрывается кругом от кнопки: все цвета меняются разом, анимации блоков не сбиваются */
    var r=themeBtn.getBoundingClientRect(),x=r.left+r.width/2,y=r.top+r.height/2;
    root.style.setProperty('--tx',x+'px');root.style.setProperty('--ty',y+'px');
    root.style.setProperty('--tr',Math.ceil(Math.hypot(Math.max(x,innerWidth-x),Math.max(y,innerHeight-y)))+'px');
    root.classList.add('vt-theme');
    function done(){root.classList.remove('vt-theme')}
    try{d.startViewTransition(apply).finished.then(done,done)}catch(err){done();apply()}
  });
  syncTheme();

  /* Меню на телефоне */
  var menu=$('.menu'),menuBtn=$('.menu-btn');
  function setMenu(open){
    if(!menu)return;
    menu.classList.toggle('open',open);
    menuBtn.setAttribute('aria-expanded',open);
    d.body.style.overflow=open?'hidden':'';
  }
  if(menuBtn){
    menuBtn.addEventListener('click',function(){setMenu(!menu.classList.contains('open'))});
    menu.addEventListener('click',function(e){if(e.target.closest('a'))setMenu(false)});
    d.addEventListener('keydown',function(e){if(e.key==='Escape')setMenu(false)});
    addEventListener('resize',function(){if(innerWidth>640)setMenu(false)});
  }

  /* Почта копируется по нажатию, подпись держится две секунды */
  $$('.copy').forEach(function(b){
    b.addEventListener('click',function(){
      var text=b.dataset.copy;
      function fallback(){
        var t=d.createElement('textarea');t.value=text;t.style.position='fixed';t.style.opacity='0';
        d.body.appendChild(t);t.select();try{d.execCommand('copy')}catch(e){}d.body.removeChild(t);
      }
      if(navigator.clipboard&&navigator.clipboard.writeText)navigator.clipboard.writeText(text).catch(fallback);else fallback();
      b.classList.add('done');clearTimeout(b._t);
      b._t=setTimeout(function(){b.classList.remove('done')},2000);
    });
  });

  /* Картинка открывается на весь экран: вырастает из своего места на странице и возвращается в него */
  $$('.zoom').forEach(function(z){
    z.addEventListener('click',function(){
      if(!window.HTMLDialogElement)return;
      var src=z.firstElementChild,dlg=el('dialog','light'),copy=src.cloneNode(true);
      var morph=d.startViewTransition&&!still.matches;
      dlg.innerHTML='<form method="dialog"><button class="btn ghost">'+T[lang].close+'</button></form>';
      dlg.appendChild(copy);
      dlg.addEventListener('close',function(){dlg.remove()});
      /* Одно имя на двоих: браузер сам растягивает схему от одного положения к другому */
      function pass(from,to,change){
        from.style.viewTransitionName='zoomed';
        function clear(){to.style.viewTransitionName=''}
        try{
          d.startViewTransition(function(){from.style.viewTransitionName='';to.style.viewTransitionName='zoomed';change()}).finished.then(clear,clear);
        }catch(err){from.style.viewTransitionName='';change()}
      }
      function open(){d.body.appendChild(dlg);dlg.showModal()}
      function shut(e){
        if(!morph||!dlg.open)return;
        e.preventDefault();
        pass(copy,src,function(){dlg.close();dlg.remove()});
      }
      dlg.querySelector('form').addEventListener('submit',shut);
      dlg.addEventListener('cancel',shut);
      if(morph)pass(src,copy,open);else open();
    });
  });

})();
