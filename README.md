# Портфолио Sarvar

Личный сайт C#/.NET-разработчика. Дизайн — «Вариант C» из pen.dev (Page 3), вёрстка и анимации взяты из HTML-прототипа `portfolio-c`.

## Как устроено

Один проект на ASP.NET Core (.NET 10): бэкенд сам собирает страницы (Razor Pages) с готовым HTML.
Поэтому сайт работает и индексируется без JavaScript, а скрипт только добавляет анимации, смену языка и темы.

```
src/Portfolio.Web/
  content/content.json      весь текст сайта на русском и английском, контакты, проекты, опыт
  Content/                  модель контента, загрузка с перечитыванием на лету, тег-хелпер l="…"
  Pages/                    главная, страница проекта /projects/{slug}, 404, 500
  wwwroot/css/site.css      стили из прототипа + дополнения в конце файла
  wwwroot/js/site.js        анимации, RU/EN, тема, меню — из прототипа
  wwwroot/img/              portrait.jpg (положить), og.png — картинка для соцсетей
  wwwroot/files/            cv.pdf (положить)
tests/Portfolio.Tests/      проверки страниц, 404, API, отсутствия заглушек
tools/og.html               шаблон картинки для соцсетей
```

Адреса:

| адрес | что |
|---|---|
| `/` | главная |
| `/projects/{slug}` | страница проекта (tikuv, debits, real-estate) |
| `/cv` | скачать резюме (404, пока нет `wwwroot/files/cv.pdf`) |
| `/api/content` | весь опубликованный контент в JSON |
| `/api/projects/{slug}` | один проект в JSON |
| `/sitemap.xml`, `/robots.txt` | для поисковиков |
| `/healthz` | проверка, что сервис жив |

## Запуск

```bash
dotnet run --project src/Portfolio.Web        # http://localhost:5169
dotnet test                                   # тесты
docker compose up --build                     # http://localhost:8080
```

## Как менять тексты

Всё в `src/Portfolio.Web/content/content.json`. Каждый текст — пара `{"ru": "…", "en": "…"}` или одна строка, если она одинаковая на обоих языках.
Файл перечитывается на лету: сохранили — обновили страницу. Если в файле ошибка, сайт продолжает показывать прежний контент, а ошибка пишется в лог.

- Проект скрывается флагом `"published": false` (так сейчас скрыт Alime-med).
- Первая цифра на главной считается сама от `profile.careerStart`, третья — по числу опубликованных проектов.
- Кнопки Telegram, почта, GitHub, LinkedIn появляются, только когда заполнены поля в `links`.
- Портрет и резюме появляются, когда файлы лежат по путям `profile.photo` и `links.cv`.

## Что ещё заполнить

- [ ] Фамилия (сейчас везде «Sarvar») — `profile.name`, `profile.title`
- [ ] Telegram, почта, GitHub, LinkedIn — `links`
- [ ] Портрет 4:5 → `wwwroot/img/portrait.jpg`
- [ ] Резюме → `wwwroot/files/cv.pdf`
- [ ] Адрес сайта для sitemap — `Site:BaseUrl` в appsettings.json или переменная `Site__BaseUrl`
- [ ] Английские тексты — черновой перевод, стоит вычитать
- [ ] Реальные истории «было → стало» по BePro, Lekko, UZINFOCOM (раздел 11 контент-базы) — для них в вёрстке есть блоки с цифрами из макета

## Деплой на VPS (mee.esar.uz)

Сайт живёт в `/srv/mee` на VPS и работает за общим Caddy из `/srv/edge` (docker-сеть `edge`).

Обновить сайт:

```bash
cd /srv/mee && git pull && docker compose -p mee -f docker-compose.yml -f compose.prod.yml up -d --build
```

Тексты (`content.json`), портрет и резюме подключены как тома: после `git pull` они меняются без пересборки.
Блок домена в `/srv/edge/Caddyfile`: `mee.esar.uz { encode zstd gzip; reverse_proxy mee-app:8080 }`.
