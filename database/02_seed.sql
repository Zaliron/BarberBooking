-- =====================================================================
--  BarberBooking — демонстрационные данные
--  Пароли: PBKDF2-SHA256, 210 000 итераций, соль 16 байт, ключ 32 байта.
--  Учётные записи только для локальной учебной демонстрации.
--    admin   / Admin123!
--    manager / Manager123!
--    client  / Client123!
--  Остальные клиенты — пароль Client123!.
-- =====================================================================

BEGIN;

-- ---------------------------------------------------------------------
-- Пользователи (хеши рассчитаны скриптом tools/hash_password.py)
-- ---------------------------------------------------------------------
INSERT INTO users (login, full_name, phone, email, password_hash, password_salt, role_id) VALUES
    ('admin',       'Алексей Смирнов',  '+7 900 100-10-01', 'admin@barberbooking.local',
     '\xc2bc395677de5f6fde6d6af8b1b1dbd41c1c73e9ea8776b32623937f1ff59166',
     '\xa3f1c2d4e5b60718293a4b5c6d7e8f90', 1),

    ('manager',     'Ольга Кузнецова',  '+7 900 100-10-02', 'manager@barberbooking.local',
     '\x9e9059d23e9f6b476671c774b761182b6fb5d46de58e5938099e4cae59146f1a',
     '\xb4e2d3c5f6a71829304b5c6d7e8f9012', 2),

    ('client',      'Иван Иванов',      '+7 900 100-10-03', 'client@barberbooking.local',
     '\x060d614ef56c81a16f11dd10d345b75855a7d6dda83baff05775860147449933',
     '\xc5f3e4d6a7b81920314c5d6e7f809123', 3),

    ('ivan.petrov', 'Иван Петров',      '+7 900 200-20-01', 'ivan.petrov@example.com',
     '\x417be186b6b8d96533767daef36d87144df0e7d5193528320e118dda8ba2e6e3',
     '\xd6a4f5e7b8c92031425d6e7f80912345', 3),

    ('sergey.k',    'Сергей Кузнецов',   '+7 900 200-20-02', 'sergey.k@example.com',
     '\x4045e0b166d0eeabca40f01c4027ca007f6080cf09b5f8e307f677bc3bb4082d',
     '\xe7b5a6f8c9d03142536e7f8091234567', 3),

    ('pavel.n',     'Павел Новиков',     '+7 900 200-20-03', 'pavel.n@example.com',
     '\x52f2946ac7a3cec17cf11946778530688912a0a659b4d80dfb628981461fe382',
     '\xf8c6b7a9d0e14253647f809123456789', 3),

    ('roman.z',     'Роман Зайцев',      '+7 900 200-20-04', 'roman.z@example.com',
     '\x77d5df4b3e428f82f2a8562373ae923d47b53089b74799389c9bb8ad0bea2104',
     '\x09d7c8b0e1f25364758a90123456789a', 3),

    ('kirill.l',    'Кирилл Лебедев',    '+7 900 200-20-05', 'kirill.l@example.com',
     '\xda2681e2b4243ec79d528a6f7cf2077c7329f04ba97bccc77610369331718be3',
     '\x1ae8d9c1f2036475869b0123456789ab', 3),

    ('denis.e',     'Денис Егоров',      '+7 900 200-20-06', 'denis.e@example.com',
     '\x1c84a5a21250e5e8a322462c295d9448791a7b1358da3759f3c63095168f6fc9',
     '\x2bf9e0d20314758697ac123456789abc', 3)
ON CONFLICT (login) DO NOTHING;

-- ---------------------------------------------------------------------
-- Барберы
-- ---------------------------------------------------------------------
INSERT INTO barbers (full_name, phone, specialization, experience_years) VALUES
    ('Александр Волков', '+7 900 300-30-01', 'Топ-барбер, классические стрижки', 8),
    ('Дмитрий Соколов',  '+7 900 300-30-02', 'Фейд, стрижка машинкой',           5),
    ('Максим Орлов',     '+7 900 300-30-03', 'Борода, королевское бритьё',       6),
    ('Артём Беляев',     '+7 900 300-30-04', 'Модельные стрижки, стайлинг',      3),
    ('Тимур Рахимов',    '+7 900 300-30-05', 'Детские стрижки, уход',            4)
ON CONFLICT (full_name) DO NOTHING;

-- ---------------------------------------------------------------------
-- Услуги
-- ---------------------------------------------------------------------
INSERT INTO services (name, description, price, duration_minutes) VALUES
    ('Мужская стрижка',        'Стрижка любой сложности, мытьё и укладка', 1500.00, 60),
    ('Стрижка машинкой',       'Быстрая стрижка машинкой без укладки',     1000.00, 30),
    ('Королевское бритьё',     'Бритьё опасной бритвой, горячее полотенце', 2000.00, 60),
    ('Оформление бороды',      'Коррекция формы и контуров бороды',         900.00, 30),
    ('Комплекс: стрижка и борода', 'Полный образ: стрижка плюс борода',    2500.00, 90),
    ('Детская стрижка',        'Стрижка для детей до 12 лет',              1200.00, 45),
    ('Камуфляж седины',        'Тонирование седых волос',                  1800.00, 60),
    ('Укладка и стайлинг',     'Укладка перед мероприятием',                800.00, 30)
ON CONFLICT (name) DO NOTHING;

-- ---------------------------------------------------------------------
-- Демонстрационные записи (даты привязаны к текущему дню)
-- ---------------------------------------------------------------------
WITH demo(day_offset, slot, barber_name, service_name, client_login, status, note) AS (
    VALUES
        (-6, time '10:00', 'Александр Волков', 'Мужская стрижка',             'client',      'Выполнена',   NULL),
        (-6, time '12:00', 'Дмитрий Соколов',  'Стрижка машинкой',            'ivan.petrov', 'Выполнена',   NULL),
        (-5, time '15:00', 'Максим Орлов',     'Королевское бритьё',          'sergey.k',    'Выполнена',   NULL),
        (-5, time '18:00', 'Артём Беляев',     'Оформление бороды',           'client',      'Отменена',    'Клиент не смог прийти'),
        (-3, time '11:00', 'Александр Волков', 'Комплекс: стрижка и борода',  'pavel.n',     'Выполнена',   NULL),
        (-2, time '16:00', 'Тимур Рахимов',    'Детская стрижка',             'roman.z',     'Выполнена',   'С сыном'),
        (-2, time '17:00', 'Дмитрий Соколов',  'Мужская стрижка',             'client',      'Выполнена',   NULL),
        (-1, time '13:00', 'Максим Орлов',     'Камуфляж седины',             'kirill.l',    'Выполнена',   NULL),
        (-1, time '19:00', 'Артём Беляев',     'Укладка и стайлинг',          'denis.e',     'Отменена',    'Перенос по просьбе клиента'),
        ( 0, time '12:00', 'Александр Волков', 'Мужская стрижка',             'client',      'Подтверждена', 'Постоянный клиент'),
        ( 0, time '14:00', 'Дмитрий Соколов',  'Комплекс: стрижка и борода',  'ivan.petrov', 'Подтверждена', NULL),
        ( 0, time '16:00', 'Максим Орлов',     'Оформление бороды',           'sergey.k',    'Ожидает',     NULL),
        ( 0, time '18:00', 'Тимур Рахимов',    'Мужская стрижка',             'pavel.n',     'Ожидает',     NULL),
        ( 1, time '10:00', 'Артём Беляев',     'Королевское бритьё',          'client',      'Ожидает',     NULL),
        ( 1, time '11:00', 'Александр Волков', 'Мужская стрижка',             'roman.z',     'Подтверждена', NULL),
        ( 1, time '13:00', 'Дмитрий Соколов',  'Стрижка машинкой',            'kirill.l',    'Ожидает',     NULL),
        ( 1, time '15:00', 'Максим Орлов',     'Комплекс: стрижка и борода',  'denis.e',     'Подтверждена', NULL),
        ( 2, time '12:00', 'Тимур Рахимов',    'Мужская стрижка',             'ivan.petrov', 'Ожидает',     NULL),
        ( 2, time '17:00', 'Александр Волков', 'Оформление бороды',           'client',      'Ожидает',     NULL),
        ( 3, time '11:00', 'Дмитрий Соколов',  'Королевское бритьё',          'sergey.k',    'Подтверждена', NULL),
        ( 3, time '14:00', 'Артём Беляев',     'Детская стрижка',             'pavel.n',     'Ожидает',     NULL),
        ( 4, time '10:00', 'Максим Орлов',     'Мужская стрижка',             'roman.z',     'Ожидает',     NULL),
        ( 4, time '16:00', 'Тимур Рахимов',    'Комплекс: стрижка и борода',  'client',      'Ожидает',     NULL),
        ( 5, time '12:00', 'Александр Волков', 'Камуфляж седины',             'kirill.l',    'Подтверждена', NULL),
        ( 5, time '18:00', 'Дмитрий Соколов',  'Мужская стрижка',             'denis.e',     'Ожидает',     NULL)
)
INSERT INTO appointments (client_id, barber_id, service_id, starts_at, duration_minutes, price, status, comment, created_by)
SELECT u.id,
       b.id,
       s.id,
       current_date + d.day_offset + d.slot,
       s.duration_minutes,
       s.price,
       d.status,
       d.note,
       a.id
FROM demo d
JOIN users    u ON u.login = d.client_login
JOIN barbers  b ON b.full_name = d.barber_name
JOIN services s ON s.name = d.service_name
CROSS JOIN (SELECT id FROM users WHERE login = 'admin') a
WHERE NOT EXISTS (SELECT 1 FROM appointments)   -- курируемые записи только в пустую базу
  AND NOT EXISTS (
    SELECT 1 FROM appointments x
    WHERE x.barber_id = b.id
      AND x.starts_at = current_date + d.day_offset + d.slot
);

-- ---------------------------------------------------------------------
-- Демонстрационный объём: 100 клиентов (требование «не менее 100 записей»)
-- Пароль всех сгенерированных клиентов: Client123! (у каждого своя соль)
-- ---------------------------------------------------------------------
INSERT INTO users (login, full_name, phone, email, password_hash, password_salt, role_id) VALUES
    ('client001', 'Смирнов Александр', '+7 900 600-00-01', 'client001@example.com', '\x61b598b7bb6bd2fee04d165e1bf074286a3eb5998242d9fad1d700516944cfcd', '\x752e1abd9cbd1bad0b4bb02cd5753cea', 3),
    ('client002', 'Смирнов Дмитрий', '+7 900 600-00-02', 'client002@example.com', '\xb791b73fc2f6e83baa1925809ebd586d931b454ed9eecc5f2f81a108959f4f94', '\x76607d7c3b76bbec559644d65c3402bb', 3),
    ('client003', 'Смирнов Максим', '+7 900 600-00-03', 'client003@example.com', '\x2e7f683f4a115d1d8566fb220071f0c9d3e121807900cbb943db2f083412d2cc', '\xbf1d98f1a9ea9c03e7c216447c1dbf8b', 3),
    ('client004', 'Смирнов Сергей', '+7 900 600-00-04', 'client004@example.com', '\x9efd2a530e6b8739ea25b7dd1b24ccb2313fb2271dba954324b7ec9727c634c6', '\x8daf74d039282dca265ea7fa928122d6', 3),
    ('client005', 'Смирнов Андрей', '+7 900 600-00-05', 'client005@example.com', '\xa0478a70e437daa39d4b7049bd974de55f7ad3e64498193a8cb1ce23952c0b68', '\x57e073110588bb79770cb4280468327f', 3),
    ('client006', 'Смирнов Алексей', '+7 900 600-00-06', 'client006@example.com', '\x4b84913bf1651f9f06b7b89756a73c0487840fbb12c8473825882621fb65c055', '\x1fc210a8ea10cfeaa2f5a0f11f1e8e16', 3),
    ('client007', 'Смирнов Иван', '+7 900 600-00-07', 'client007@example.com', '\x98304bef58f1cbd9972d36b30f6fa147d00ff56ae9b19334b67e75d00dd252a6', '\xcd882a21fca4393307915954cbcbac23', 3),
    ('client008', 'Смирнов Михаил', '+7 900 600-00-08', 'client008@example.com', '\xa55412351f1d055ef4b6869d13591ad9e94a4afe13cf22534f6ab0c5203d00c0', '\x453fe3cea03e3eeb0ad503b8c039eb24', 3),
    ('client009', 'Смирнов Артём', '+7 900 600-00-09', 'client009@example.com', '\xa204221fcb9f7c4caac03f2bf0fee44fc22b4005799897f66feda438bb6ff074', '\x36dc8ac8b902162eb84648432d3ef6a1', 3),
    ('client010', 'Смирнов Никита', '+7 900 600-00-10', 'client010@example.com', '\xbb32b5657abab16db7f85f98538a1737ffef0f3339790a1793012effa9cac3ea', '\x2a29ac8e8eee63dd84fd5864a1f80cd9', 3),
    ('client011', 'Иванов Александр', '+7 900 600-00-11', 'client011@example.com', '\xdb2db3d1ff350344374d790696b83052cba1acfc9bac36d6a2c991eeb9b7b042', '\x20b913cf6a716a6b0802c4a0e85c4dd3', 3),
    ('client012', 'Иванов Дмитрий', '+7 900 600-00-12', 'client012@example.com', '\x95aea6c712bd32d7cf051af3a9dd28a2d979adbbcf9c087608b4d6638249d591', '\xc14dece906708012e3a7eb2d3013c126', 3),
    ('client013', 'Иванов Максим', '+7 900 600-00-13', 'client013@example.com', '\xd6da933de7d8c9e73ef25c19141e41b4d4c6410bcbce25bcfa394bad218ccac0', '\x3fb18d0f395b385bbd27df648cad019d', 3),
    ('client014', 'Иванов Сергей', '+7 900 600-00-14', 'client014@example.com', '\x659d4f868f74350c23d87e81bc33c491e73b71b40e5d035a3adb0c4675cca045', '\x05f27c89b408ef5e9699dbf184fae8f7', 3),
    ('client015', 'Иванов Андрей', '+7 900 600-00-15', 'client015@example.com', '\x7f068326bb1074f47128d18bed67b3bc2bd30ea522d15113db908db4b10dfa6b', '\x1a95aa1ecd847e3124394d93069f0430', 3),
    ('client016', 'Иванов Алексей', '+7 900 600-00-16', 'client016@example.com', '\xb21ee9c5806800bec53a909f9eeda462c239279b1445a0474f0b660861121d40', '\x4f336cf3d19717021a68822c90765b12', 3),
    ('client017', 'Иванов Иван', '+7 900 600-00-17', 'client017@example.com', '\x06812becd0aab38eae34f12ac27bb86140cac54721afa5bc2dd4e9428afe93c1', '\xbbe6cb586e8c969b382b1f386f4be504', 3),
    ('client018', 'Иванов Михаил', '+7 900 600-00-18', 'client018@example.com', '\xfa900dfaf966bced08384f223627816079b8a48903cd42c1b51c0e2bdd94a42f', '\x6ce75a05307f2cb06194cc4e46ef8bd3', 3),
    ('client019', 'Иванов Артём', '+7 900 600-00-19', 'client019@example.com', '\x265b8e19eaeb097a1c8750f296c1f5cf00ac0afd08e073a647fb85ad6f3e2f4e', '\x1fe04346c768fb69afe707560304ec42', 3),
    ('client020', 'Иванов Никита', '+7 900 600-00-20', 'client020@example.com', '\x216d7055354cc268040759a2837026706e0a457c1061d274b1cf72d0d3426cc7', '\x0be64bab487e6e86deb67eec3f2397e5', 3),
    ('client021', 'Кузнецов Александр', '+7 900 600-00-21', 'client021@example.com', '\x7d1f17d999df9e7bb11102a4fcbaef104861a3a94225be5f789f391ff256a9d2', '\xd2394af127b5a328a9e025e45d5ba66b', 3),
    ('client022', 'Кузнецов Дмитрий', '+7 900 600-00-22', 'client022@example.com', '\xf7d6801a6014cb6f392aa197b6d577efa97d4e5eedbe41ff393df6c43597f49a', '\x50b7fc6d6e5a3031a6267ac6c020a73b', 3),
    ('client023', 'Кузнецов Максим', '+7 900 600-00-23', 'client023@example.com', '\x8fa9f20703431af695418bb1c7abb9ad958fd25897373fbd5ce0777166cc5140', '\xf983b6c35e23458a80737892aa386807', 3),
    ('client024', 'Кузнецов Сергей', '+7 900 600-00-24', 'client024@example.com', '\x83696864b39c38a8c0c80781ebeda2d77c0639e0e9bd84bb5b1b74fa140549d0', '\xbf1f1ceaa6ebce8819d4ea5a14cbdb4b', 3),
    ('client025', 'Кузнецов Андрей', '+7 900 600-00-25', 'client025@example.com', '\x797eb27a46552b92547d02e43150bcd50a83a35bfbd9c7a9f2cb1836f56ac7f6', '\x60096c21cd8fab69827b57c83be00ad8', 3),
    ('client026', 'Кузнецов Алексей', '+7 900 600-00-26', 'client026@example.com', '\x85126920dbfdf68657593c82b4be7ecae5bf1b4fb114d7a6b0b77513a7ccf794', '\xde63aef6074b7adbbac2643ebae559fb', 3),
    ('client027', 'Кузнецов Иван', '+7 900 600-00-27', 'client027@example.com', '\x379e054afc43b9d2062a9c35a350bf04b11f1929bd02cd0b6a3e796030de5922', '\xe7b9828fc6eecd3d4257381253ed3c99', 3),
    ('client028', 'Кузнецов Михаил', '+7 900 600-00-28', 'client028@example.com', '\xa54d0345ed7b11d7a6bc5e9851483d31a7595fba19b305f46c89110747d91278', '\x416dd46583d13ecb6d037cded74baac8', 3),
    ('client029', 'Кузнецов Артём', '+7 900 600-00-29', 'client029@example.com', '\xa258764db921f8fbcd176d15eecd50c1aaadfab3d3245f3d87642638159ce3db', '\x7b1aa615e7fae421583243407d253afa', 3),
    ('client030', 'Кузнецов Никита', '+7 900 600-00-30', 'client030@example.com', '\x0e9fd51f32dccf4056c576d2a5383ed0cfa9ca8a49ca0ecc3cdc1f9656a92f62', '\x032fe5e88f871d778982dd982c29167f', 3),
    ('client031', 'Соколов Александр', '+7 900 600-00-31', 'client031@example.com', '\x8d5245df23b4d7908d96a84f8d8f0499aae0edc45b11e531c2aa5cd1c1c33dc8', '\x06061933257e089c13076528c5bc86a4', 3),
    ('client032', 'Соколов Дмитрий', '+7 900 600-00-32', 'client032@example.com', '\xa888265903151c5fdecbc5928caf656443773eda27479ffef3e02c042f4f66ba', '\xfb120f37366d7b6734f83332d761f8b1', 3),
    ('client033', 'Соколов Максим', '+7 900 600-00-33', 'client033@example.com', '\x7a5d1921e82595ac281c61ba8c74935ab2c1d97573ba5ce82d4d09c5f4a55cf8', '\xa09f84ee5034796746f0fe6b4604a316', 3),
    ('client034', 'Соколов Сергей', '+7 900 600-00-34', 'client034@example.com', '\x60a50c3ac68c652493784d99595c0f93d77d8600d044f620901e9a0189899e60', '\xa196658a377fd1fc0d7beb820f827f36', 3),
    ('client035', 'Соколов Андрей', '+7 900 600-00-35', 'client035@example.com', '\x9cbbbffc443d55b4df707c5d53e640aec275da9e5a8e369c687126a87ee5b6d6', '\x20468ad14cd7b33ab2aa725b32ba0c1f', 3),
    ('client036', 'Соколов Алексей', '+7 900 600-00-36', 'client036@example.com', '\x6e3d1487a52cb62657fa3ae77efaedd818c5752b9f19d518d8862d65392032fa', '\x3c5ec9b5d5545a4bafd238df1ca8dcdb', 3),
    ('client037', 'Соколов Иван', '+7 900 600-00-37', 'client037@example.com', '\x014b00f377952c20bfda82ed8066225f60dfa65e7c00b200828ced17cf07d3c1', '\xe3d5b8b56072a740f83e9aaa2b824972', 3),
    ('client038', 'Соколов Михаил', '+7 900 600-00-38', 'client038@example.com', '\xa924391a8974b895d4d2fb280c12247c690226579f0b91b0a323ec832a2a6502', '\x1e202ea0785799da081eaa52133b6f06', 3),
    ('client039', 'Соколов Артём', '+7 900 600-00-39', 'client039@example.com', '\x0adb9ec2987bdd9fa308acb6d51fe71ced0d314ac0d3990120301976ddd2071f', '\x2f8e07867e9ada6b6d81adad48c9fc05', 3),
    ('client040', 'Соколов Никита', '+7 900 600-00-40', 'client040@example.com', '\x31372f81364277965de8457d7760d3b8f1737c4997d8f0612127776764c2e46c', '\xa3586cea72b85c85b21b64975f5a7bf9', 3),
    ('client041', 'Попов Александр', '+7 900 600-00-41', 'client041@example.com', '\x84fdb4def2fbb88efce0dc30374583c4ea3e584600f289684eaa1b327e97174d', '\x65369319a7e7ce52212908da2ef35d50', 3),
    ('client042', 'Попов Дмитрий', '+7 900 600-00-42', 'client042@example.com', '\xe6a02de31fd1a6130c0cc0ef023817994663abc4de2dead2afc0593f0d2f6385', '\xa772a24d86e8f7a62321731139533de9', 3),
    ('client043', 'Попов Максим', '+7 900 600-00-43', 'client043@example.com', '\x36d2fe6a38fcd32d3b18f935d476d6716deb237a650a09908100c49427953ff9', '\x6a62efedf4b654de89f138d8e8467af4', 3),
    ('client044', 'Попов Сергей', '+7 900 600-00-44', 'client044@example.com', '\xb8ca2d9732b295f2c287802aebe24d3406ad1357bac64ee21dd3d7c5c651f00b', '\x35b86d8d5118d1f1fdc65b2ed3960bb0', 3),
    ('client045', 'Попов Андрей', '+7 900 600-00-45', 'client045@example.com', '\xe27793e3b9f431871864282e680e9a4740464dc2d39ea899a0acfdbb755423f7', '\xc0f2b91f57ebc2ef5018c3b48d6b6a57', 3),
    ('client046', 'Попов Алексей', '+7 900 600-00-46', 'client046@example.com', '\x8013b519677f8817d35139faa042ec678999667b806941dac47aa9e2a565a4d4', '\x7c96a7608860ffe7ccf5faf3f2c1d152', 3),
    ('client047', 'Попов Иван', '+7 900 600-00-47', 'client047@example.com', '\x0c7e7d870fab31b6fe44c451e347ba699316212b2d295252408763e2fc61bb07', '\x6f95e9c09569c46f3f1c381b41ac9ce9', 3),
    ('client048', 'Попов Михаил', '+7 900 600-00-48', 'client048@example.com', '\x4d6d8f6ff3ca2658e4c9ba82fada158ab992f5602bac0e3657d7dd64b3f3e372', '\xbb1ae75d24d39b5ad82d837f9f48b593', 3),
    ('client049', 'Попов Артём', '+7 900 600-00-49', 'client049@example.com', '\xdf6408fafe4f704c2a06da973e631e2d012d9a3df47874d06d1a9ef7a1a863f2', '\xe26f7839034833a656b0d52efb2e64db', 3),
    ('client050', 'Попов Никита', '+7 900 600-00-50', 'client050@example.com', '\x74049b3e94fbfe2397ec6341a51ce9b1cc873157b5fea36707a65d4ca053b8d4', '\x788bbe9b97fcac2d20181172cb1ff8c1', 3),
    ('client051', 'Лебедев Александр', '+7 900 600-00-51', 'client051@example.com', '\x401fcd75d9c6dad5c5ef2e1c01a2666048cbda3272826c8fc9cb62fb0da74c15', '\x39299bc090e3ec36011a31cff10af41d', 3),
    ('client052', 'Лебедев Дмитрий', '+7 900 600-00-52', 'client052@example.com', '\x084324c885eae7ef82e43099147a3568fb230e09292e44658d47facbb8506eb5', '\x45e921afcc007875c11a70ea3acb934e', 3),
    ('client053', 'Лебедев Максим', '+7 900 600-00-53', 'client053@example.com', '\xac5be231616510457771c0b9023a0979a522f9c901baaa4a71413111bb5ecd6a', '\x274726ec34ea8da80a4d48f2bc7a9d80', 3),
    ('client054', 'Лебедев Сергей', '+7 900 600-00-54', 'client054@example.com', '\x009f377d33fe572cdd2e115368561e816661c19596ec977ad45e8dcd42ca76e4', '\xa7fa2e2f16422c0b2cfa5815d7c7c18d', 3),
    ('client055', 'Лебедев Андрей', '+7 900 600-00-55', 'client055@example.com', '\xf09a03f9dc384e35e55bb59bf10b1d82f878a1e6204ae64bc5ed598c1c3b65c5', '\x9eb5ba1d025897ab27bc9c1fdd3cd8da', 3),
    ('client056', 'Лебедев Алексей', '+7 900 600-00-56', 'client056@example.com', '\x7052cfe7cb6b554b64450ca27516c73e45b6beb271130ff9a5bdde4801ae4751', '\xab0a7685c608e98afccf21920653d231', 3),
    ('client057', 'Лебедев Иван', '+7 900 600-00-57', 'client057@example.com', '\xacfa7fe7753d67503193bf2cfba4399b2e289510449a8852392bc11eae828573', '\x803daedccd5941766ab95b61bbd6c9b9', 3),
    ('client058', 'Лебедев Михаил', '+7 900 600-00-58', 'client058@example.com', '\x2f89fbd9a2cf4027d270d13c5b6d584c9fb924b9dd99fd041c32e2f95c31371b', '\x05898895e3ce59da76b502f0dff77c02', 3),
    ('client059', 'Лебедев Артём', '+7 900 600-00-59', 'client059@example.com', '\x0c56bec058b03367bb56f10cef3d9b5e65d9865065b5fe858b7e6977faa36486', '\x36ea3d2e68446836f5425611839aaa5f', 3),
    ('client060', 'Лебедев Никита', '+7 900 600-00-60', 'client060@example.com', '\xcf110a72d38eac81f93bde76d3ae9ccc158e5edcf472f2678f6404a0f5a7406c', '\xaa3631cd83c50a3b72cf61bf66b06d1a', 3),
    ('client061', 'Козлов Александр', '+7 900 600-00-61', 'client061@example.com', '\xcf8561582de0d46f391ac7ebc8a70d41a3d8a8434b1cd47c62434845e5ab050b', '\xa2c6d575d1d288d5bc494a65a4c97b99', 3),
    ('client062', 'Козлов Дмитрий', '+7 900 600-00-62', 'client062@example.com', '\x2160b9cfdb7871f357a2103e8775009f52049e393c8f10da337c989434423511', '\x3dfb9b5ec68ed4af33f5f82bd9648f55', 3),
    ('client063', 'Козлов Максим', '+7 900 600-00-63', 'client063@example.com', '\x9adac9a830cdf4c19faf0dc89b76c5b0c11e0afef790cfc0b48d95d96a443c5c', '\xfa1cebd9e2d9895a8cd069b3cc744067', 3),
    ('client064', 'Козлов Сергей', '+7 900 600-00-64', 'client064@example.com', '\xcf17bd94c60eb7995b2994ba01e7654cc3a1f86140eb2a62d11176690dda93ee', '\x290dd01036289af930fe840104535e11', 3),
    ('client065', 'Козлов Андрей', '+7 900 600-00-65', 'client065@example.com', '\x83b725bd1f0592fc331a17f43e604659899818b6b63a66bb9470224431b626a4', '\xde94fe93d8ec7a1b9dbacfd628cbe750', 3),
    ('client066', 'Козлов Алексей', '+7 900 600-00-66', 'client066@example.com', '\xef4d6ac2a4577fdbbaa98d46b0d5a3c8cba6b0243269161575158b9370c86584', '\xfd755ccc9c553d6bf921fc08c5bd8ba9', 3),
    ('client067', 'Козлов Иван', '+7 900 600-00-67', 'client067@example.com', '\x1888e4e6c1957b5237d2d1cb94b86c2f9253c7328c5d37cef14e7e52c0c6c27a', '\xd66dca87667b196eba61e553081c62a7', 3),
    ('client068', 'Козлов Михаил', '+7 900 600-00-68', 'client068@example.com', '\x091231f269cf4b226d638d9dfbeb223d37eb936325b4af066f5353e97dad4be2', '\xc70bda513c66556991383ac2c63475b4', 3),
    ('client069', 'Козлов Артём', '+7 900 600-00-69', 'client069@example.com', '\x767801a8af9b996dc4e1e1baf480dc8b2863ba0118d6241102923aeab2bad7ad', '\xa5ea91a680dcadd4a07e1982ffb93767', 3),
    ('client070', 'Козлов Никита', '+7 900 600-00-70', 'client070@example.com', '\xd1928e45ff3e8730f374fe16b29d40e2f0d6d516403e3fc539c9beebe487cab4', '\xd6018698ad8ca77edb87b584e9a008db', 3),
    ('client071', 'Новиков Александр', '+7 900 600-00-71', 'client071@example.com', '\x7d83d0add2fefbe0a083fad136e7616a08c204ba74c8c931b77a72968e7272d2', '\xa58dd05e191f79b2604931be2433ceef', 3),
    ('client072', 'Новиков Дмитрий', '+7 900 600-00-72', 'client072@example.com', '\x7fbb29ab635647be6480b087ab0581615bfa411490978c280dba9a68b27acf9c', '\x694ce2308de77c2f2bf02a5cb77c1f73', 3),
    ('client073', 'Новиков Максим', '+7 900 600-00-73', 'client073@example.com', '\x79c5cec3c2e5650661c5983d594223227edb0794a4647a845966bfc2f201d70b', '\xa24e43c4e1ca4ebc8abefd78fae898ad', 3),
    ('client074', 'Новиков Сергей', '+7 900 600-00-74', 'client074@example.com', '\x72530a975c76786236404d2fdf15404ba46e18359328bebcae9bec341400abe5', '\xc03a354f4a87368a11025371c88f3b01', 3),
    ('client075', 'Новиков Андрей', '+7 900 600-00-75', 'client075@example.com', '\x5496cd0c1b1b9a34fcd0a5bdaa4df2c04f58ec200bb35563fd0ca76bb80c8afc', '\x72647d4a00fc6748129bcd164ee43d70', 3),
    ('client076', 'Новиков Алексей', '+7 900 600-00-76', 'client076@example.com', '\xd2187369ecd95b8fdc429d4bcbd8fff0b4490ba9043624d1955209fb1e2c69c3', '\x7f7d2c1937c7e412136605f0ce3aebf6', 3),
    ('client077', 'Новиков Иван', '+7 900 600-00-77', 'client077@example.com', '\xa858d5f72441a8aa4692551788de497bf99faf4e72db65cf1ae999343a7eb4fd', '\x3a92c42b5257cd5d781c0343b27192c8', 3),
    ('client078', 'Новиков Михаил', '+7 900 600-00-78', 'client078@example.com', '\x816f1d365a1aa75fe1cfc06b1fe6194e8327176a3dd2e34a218b3a9fe19f39a8', '\xc5cb2c9a853b13d53b5e4e464f6b0451', 3),
    ('client079', 'Новиков Артём', '+7 900 600-00-79', 'client079@example.com', '\xd878fd6c33722eab9410c3c426b1ffcb2dfa6607503c9334374f0430ef05b506', '\xb50768ea09b1630902a1b936623c77cb', 3),
    ('client080', 'Новиков Никита', '+7 900 600-00-80', 'client080@example.com', '\x2164ca02a3b8b04e377094683c62f8bdda122ae4e6b67283cf5d14ed89d17b9f', '\xebbe0a156ca3a7c220d909e5cd158422', 3),
    ('client081', 'Морозов Александр', '+7 900 600-00-81', 'client081@example.com', '\xe538f300ed92a5521a499a09cbfade3bd0be0b31bacd27a74f664d7159913c3c', '\x46d610599b33bd75f581624d1f9e6237', 3),
    ('client082', 'Морозов Дмитрий', '+7 900 600-00-82', 'client082@example.com', '\xdd1410d26f9fc5ebff0df6dc57a8061d157f13da1d73d7e6b6b10b8a4d0d9b5e', '\x04cf363a363649bdfed02226b91e1e82', 3),
    ('client083', 'Морозов Максим', '+7 900 600-00-83', 'client083@example.com', '\x8d7ba60ca04fcedad166c739d9a633c0e195ddc9a49c7317a882da8c5f03a910', '\xa872c8a1fdb303ea75fb4a77d4bac8dc', 3),
    ('client084', 'Морозов Сергей', '+7 900 600-00-84', 'client084@example.com', '\x6e2a7b27c717ebdace184f575de5db03cbea98068bcdace8a9e2b2243179195a', '\xbd34833bf18dcbb1b4e83dcfc45dda38', 3),
    ('client085', 'Морозов Андрей', '+7 900 600-00-85', 'client085@example.com', '\xdffacf80097e86041cf138bf8a9ae02cf0844590c0a8e21f228ca5ffc95f65ee', '\x80e7808531cdf21ff94828b0a5bba258', 3),
    ('client086', 'Морозов Алексей', '+7 900 600-00-86', 'client086@example.com', '\xf4fa77ca10af160a02f4f185221b970800ea3702339340bd7b90d277de0d9204', '\xa13cede552e39379620b6a96a6d4db0b', 3),
    ('client087', 'Морозов Иван', '+7 900 600-00-87', 'client087@example.com', '\xd3223e1daae9adf1c03a2a4d394fcf5f9b1d1f7a7648304e83d0eaa7d2a70498', '\xbe073b867eaf3bcf9de983417251345b', 3),
    ('client088', 'Морозов Михаил', '+7 900 600-00-88', 'client088@example.com', '\xc052f2b84add4e69425597b2baaaa86134fe7675b94964c4681bc410899f3277', '\x239d252667c1ff3bad652fb52b8b6433', 3),
    ('client089', 'Морозов Артём', '+7 900 600-00-89', 'client089@example.com', '\x584b839a7bf945ef352008761de9548dd607427ae9a590d0f2f9985fda1b22fa', '\x1a0fe5b046372cb99c69abd183db2ad6', 3),
    ('client090', 'Морозов Никита', '+7 900 600-00-90', 'client090@example.com', '\x9a095fcdfb648d9953f3e68193be9d9efeaa5338aed6ba712899d9d66029841e', '\x80fc0684fd36e52890a9bc93e42affeb', 3),
    ('client091', 'Волков Александр', '+7 900 600-00-91', 'client091@example.com', '\x31d1fb694db42f88f33c2e60ae6ce30bf24f1c2872c561cee878e7b3a9204e5c', '\xb1a8cc10bab79de0d3616b2fe2d1da98', 3),
    ('client092', 'Волков Дмитрий', '+7 900 600-00-92', 'client092@example.com', '\x33d0629009e63afbb2cc5d859afbbf8354003a60ad3aa7cb7861344da8c34817', '\x52f142e10367603cd9505843257413a1', 3),
    ('client093', 'Волков Максим', '+7 900 600-00-93', 'client093@example.com', '\x28d90a4aebd3dadbe4e2e30e96c2333f10271057161d9ba917a56dba5eb9c117', '\xf24238ad5828b0b135d217ead6fdfb0b', 3),
    ('client094', 'Волков Сергей', '+7 900 600-00-94', 'client094@example.com', '\x951e052b3f81033a8c3b132dc74955dcc985d277b39e69c3948ba7fee54056c3', '\x83c3119a5b3f2195a66427c726bad66e', 3),
    ('client095', 'Волков Андрей', '+7 900 600-00-95', 'client095@example.com', '\x9772ba3b5880bd65f7480cd17bd6054d61d161c940f39fc19e83bd337e106030', '\xc42a89f05a09960b9236f82407818d2b', 3),
    ('client096', 'Волков Алексей', '+7 900 600-00-96', 'client096@example.com', '\x90d89cda2bea6dd3199a60de589074284164453ed7e2e5b42a7a0b3755b178ce', '\xac23dc9a421fca02b2498e0e067eb45c', 3),
    ('client097', 'Волков Иван', '+7 900 600-00-97', 'client097@example.com', '\x1a3baee727af734db9676f63357246fa21221946df4c4532de09581da4ae3c33', '\x63bdcc4d8a2156a250e55890b22bfbd1', 3),
    ('client098', 'Волков Михаил', '+7 900 600-00-98', 'client098@example.com', '\xcb157c63b9f68ba7cdd0645527cab3c48d95bd2ab27027cbcd13c431772627b3', '\xccc589788b256b2647333f9a63acdc4e', 3),
    ('client099', 'Волков Артём', '+7 900 600-00-99', 'client099@example.com', '\xdf2a2692aed0af61da4331e508ba6072caa78f484bc26be720f21fb044b01f5b', '\x6dc38aac251e1dcb7672500f93367ad8', 3),
    ('client100', 'Волков Никита', '+7 900 600-00-100', 'client100@example.com', '\xbc4666b9eeafc1ea02e18d1a3f3783eba9c703aa2e475dbc5799101b606693fb', '\x90b6760f23293b81244031ba1e9f2a3a', 3)
ON CONFLICT (login) DO NOTHING;

-- Архивные мастера (неактивны, не мешают выбору в записи)
INSERT INTO barbers (full_name, phone, specialization, experience_years, is_active)
SELECT 'Архивный мастер ' || lpad(i::text, 3, '0'),
       '+7 900 700-00-' || lpad((i % 100)::text, 2, '0'),
       'Архивная запись (демонстрационный объём)',
       (i % 20)::smallint,
       false
FROM generate_series(1, 95) AS i
ON CONFLICT (full_name) DO NOTHING;

-- Архивные услуги (неактивны, не мешают выбору в записи)
INSERT INTO services (name, description, price, duration_minutes, is_active)
SELECT 'Архивная услуга ' || lpad(i::text, 3, '0'),
       'Демонстрационная услуга архива',
       500 + i * 10,
       30,
       false
FROM generate_series(1, 92) AS i
ON CONFLICT (name) DO NOTHING;

-- 100 архивных записей: по 5 в день (по одной на каждого активного барбера),
-- даты вне основного демонстрационного диапазона, поэтому витрина остаётся чистой.
INSERT INTO appointments (client_id, barber_id, service_id, starts_at, duration_minutes, price, status, comment, created_by)
SELECT u.id,
       b.id,
       s.id,
       (current_date - 45 + (g.i / 5))::timestamp
           + make_interval(hours => 9 + ((g.i / 5) % 10)),
       s.duration_minutes,
       s.price,
       CASE WHEN g.i % 7 = 0 THEN 'Отменена' ELSE 'Выполнена' END,
       'Архивная демонстрационная запись',
       a.id
FROM generate_series(0, 99) AS g(i)
JOIN users u ON u.login = 'client' || lpad(((g.i % 100) + 1)::text, 3, '0')
JOIN (SELECT id, row_number() OVER (ORDER BY id) AS rn FROM barbers WHERE is_active) b
  ON b.rn = (g.i % 5) + 1
JOIN (SELECT id, duration_minutes, price, row_number() OVER (ORDER BY id) AS rn FROM services WHERE is_active) s
  ON s.rn = (g.i % 8) + 1
CROSS JOIN (SELECT id FROM users WHERE login = 'admin') a
WHERE NOT EXISTS (
    SELECT 1 FROM appointments x
    WHERE x.barber_id = b.id
      AND x.starts_at = (current_date - 45 + (g.i / 5))::timestamp
                        + make_interval(hours => 9 + ((g.i / 5) % 10))
);

COMMIT;

-- Контрольные суммы
SELECT 'users' AS entity, count(*) FROM users
UNION ALL SELECT 'barbers', count(*) FROM barbers
UNION ALL SELECT 'services', count(*) FROM services
UNION ALL SELECT 'appointments', count(*) FROM appointments;
