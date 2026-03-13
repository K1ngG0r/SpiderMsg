using System.Text;
using Terminal.Gui;
using SpiderMSG.Services;
using SpiderMSG.Protocol;
using SpiderMSG.Models;

namespace SpiderMSG.Windows;

public class MainWindow : Window
{
    private readonly SpiderUdpClient _client;
    private readonly SessionStorage _session;
    private readonly LocalStorage _localStorage;
    private readonly string _publicKey;
    private readonly string _userId;
    
    private ListView _chatList = null!;
    private TextView _messages = null!;
    private TextField _input = null!;
    private TextField _searchBox = null!;
    private Label _status = null!;
    private Label _connectionInfo = null!;
    private Label _participantsLabel = null!;
    
    private List<Chat> _chats = new();
    private Chat? _activeChat;
    private CancellationTokenSource _pollCts = new();
    private string _statusText = "";

    public MainWindow(SpiderUdpClient client, SessionStorage session, LocalStorage localStorage, string publicKey, string userId) : base(" SpiderMSG ")
    {
        _client = client;
        _session = session;
        _localStorage = localStorage;
        _publicKey = publicKey;
        _userId = userId;
        
        InitializeUI();
        LoadLocalChats();
        
        Task.Run(async () =>
        {
            try { await ConnectToVSAsync(); }
            catch (Exception ex) { Application.MainLoop?.Invoke(() => _statusText = $"❌ Ошибка: {ex.Message}"); }
        });
    }

    private void InitializeUI()
    {
        ColorScheme = new ColorScheme
        {
            Normal = new Terminal.Gui.Attribute(Color.White, Color.Black),
            Focus = new Terminal.Gui.Attribute(Color.Black, Color.White),
            HotNormal = new Terminal.Gui.Attribute(Color.White, Color.Black),
            HotFocus = new Terminal.Gui.Attribute(Color.Black, Color.White),
            Disabled = new Terminal.Gui.Attribute(Color.Gray, Color.Black)
        };

        var left = new View { X = 0, Y = 0, Width = 40, Height = Dim.Fill() };
        Add(left);
        
        // Поиск
        _searchBox = new TextField("") { X = 1, Y = 0, Width = 32 };
        _searchBox.KeyPress += OnSearchKeyPress;
        left.Add(_searchBox);
        
        var searchBtn = new Button("🔍") { X = 34, Y = 0, Width = 4 };
        searchBtn.Clicked += () => SearchChats();
        left.Add(searchBtn);
        
        var headerPanel = new View { X = 0, Y = 2, Width = 40, Height = 2 };
        left.Add(headerPanel);
        headerPanel.Add(new Label("═══ ЧАТЫ ═══") { X = 1, Y = 0 });
        
        var newChatBtn = new Button("+") { X = 28, Y = 0, Width = 3 };
        newChatBtn.Clicked += () => ShowCreateChatDialog();
        headerPanel.Add(newChatBtn);
        
        var menuBtn = new Button("⋮") { X = 32, Y = 0, Width = 3 };
        menuBtn.Clicked += () => ShowChatMenu();
        headerPanel.Add(menuBtn);
        
        _chatList = new ListView { X = 1, Y = 4, Width = 37, Height = Dim.Fill() - 10 };
        _chatList.ColorScheme = new ColorScheme
        {
            Normal = new Terminal.Gui.Attribute(Color.White, Color.Black),
            Focus = new Terminal.Gui.Attribute(Color.Black, Color.White),
            HotNormal = new Terminal.Gui.Attribute(Color.White, Color.Black),
            HotFocus = new Terminal.Gui.Attribute(Color.Black, Color.White),
            Disabled = new Terminal.Gui.Attribute(Color.Gray, Color.Black)
        };
        _chatList.OpenSelectedItem += OnChatSelected;
        left.Add(_chatList);
        
        _connectionInfo = new Label("") { X = 1, Y = Pos.Bottom(_chatList), Width = 37, Height = 1 };
        _connectionInfo.ColorScheme = new ColorScheme
        {
            Normal = new Terminal.Gui.Attribute(Color.Cyan, Color.Black),
            Focus = new Terminal.Gui.Attribute(Color.Cyan, Color.Black),
            HotNormal = new Terminal.Gui.Attribute(Color.Cyan, Color.Black),
            HotFocus = new Terminal.Gui.Attribute(Color.Cyan, Color.Black),
            Disabled = new Terminal.Gui.Attribute(Color.Gray, Color.Black)
        };
        left.Add(_connectionInfo);
        
        _participantsLabel = new Label("") { X = 1, Y = Pos.Bottom(_connectionInfo), Width = 37, Height = 1 };
        _participantsLabel.ColorScheme = new ColorScheme
        {
            Normal = new Terminal.Gui.Attribute(Color.Green, Color.Black),
            Focus = new Terminal.Gui.Attribute(Color.Green, Color.Black),
            HotNormal = new Terminal.Gui.Attribute(Color.Green, Color.Black),
            HotFocus = new Terminal.Gui.Attribute(Color.Green, Color.Black),
            Disabled = new Terminal.Gui.Attribute(Color.Gray, Color.Black)
        };
        left.Add(_participantsLabel);
        
        left.Add(new Label("↑↓ выбор | N-новый | M-меню | S-поиск") { X = 1, Y = Pos.Bottom(_participantsLabel), Width = 37 });

        Add(new Label("║") { X = 39, Y = 0, Height = Dim.Fill() });

        var right = new View { X = 40, Y = 0, Width = Dim.Fill(), Height = Dim.Fill() };
        Add(right);

        _messages = new TextView { X = 1, Y = 1, Width = Dim.Fill() - 2, Height = Dim.Fill() - 6, ReadOnly = true };
        _messages.ColorScheme = new ColorScheme
        {
            Normal = new Terminal.Gui.Attribute(Color.White, Color.Black),
            Focus = new Terminal.Gui.Attribute(Color.White, Color.Black),
            HotNormal = new Terminal.Gui.Attribute(Color.White, Color.Black),
            HotFocus = new Terminal.Gui.Attribute(Color.White, Color.Black),
            Disabled = new Terminal.Gui.Attribute(Color.Gray, Color.Black)
        };
        right.Add(_messages);

        _input = new TextField { X = 1, Y = Pos.Bottom(_messages), Width = Dim.Fill() - 10 };
        _input.ColorScheme = new ColorScheme
        {
            Normal = new Terminal.Gui.Attribute(Color.White, Color.Black),
            Focus = new Terminal.Gui.Attribute(Color.White, Color.Black),
            HotNormal = new Terminal.Gui.Attribute(Color.White, Color.Black),
            HotFocus = new Terminal.Gui.Attribute(Color.White, Color.Black),
            Disabled = new Terminal.Gui.Attribute(Color.Gray, Color.Black)
        };
        _input.KeyPress += OnInputKey;
        right.Add(_input);

        var sendBtn = new Button("Отпр") { X = Pos.Right(_input) + 1, Y = Pos.Bottom(_messages), Width = 6 };
        sendBtn.Clicked += OnSend;
        right.Add(sendBtn);

        _status = new Label(" Ожидание... ") { X = 0, Y = Pos.Bottom(_input), Width = Dim.Fill() };
        Application.MainLoop?.AddTimeout(TimeSpan.FromMilliseconds(100), _ => { _status.Text = _statusText; return true; });
        right.Add(_status);
        right.Add(new Label(" Enter-отпр | Esc-назад | Ctrl+Q-выход | P-профиль ") { X = 0, Y = Pos.Bottom(_status), Width = Dim.Fill() });

        KeyPress += OnGlobalKey;
        _chatList.SetFocus();
    }

    private void OnSearchKeyPress(KeyEventEventArgs e)
    {
        if (e.KeyEvent.Key == Key.Enter) { SearchChats(); e.Handled = true; }
    }

    private void SearchChats()
    {
        var query = _searchBox.Text?.ToString() ?? "";
        _chats = _localStorage.SearchChatsAsync(query).Result;
        _chatList.SetSource(_chats.Select(c => c.Name).ToList());
        _statusText = $"🔍 Найдено: {_chats.Count}";
    }

    private void LoadLocalChats()
    {
        try
        {
            _statusText = "📂 Загрузка чатов...";
            _chats = _localStorage.GetAllChatsAsync().Result;
            _chatList.SetSource(_chats.Select(c => c.Name).ToList());
            _statusText = $"✅ Чатов: {_chats.Count}";
        }
        catch (Exception ex) { _statusText = $"❌ Ошибка БД: {ex.Message}"; }
    }

    private async Task ConnectToVSAsync()
    {
        _statusText = "⏳ Шаг 1: Логин...";
        var session = await _client.LoginAsync("Kinggor", "testPassword");
        if (session == null) { _statusText = "❌ Логин не удался"; return; }
        
        _statusText = "⏳ Шаг 2: Запрос userId...";
        var userId = await _client.AcceptLoadRequestAsync(AcceptType.Open);
        if (string.IsNullOrEmpty(userId)) { _statusText = "❌ userId = null"; return; }
        
        _statusText = "⏳ Шаг 3: Регистрация на VS...";
        var vsSession = await _client.RegisterVSAsync();
        if (string.IsNullOrEmpty(vsSession)) { _statusText = "❌ VS сессия = null"; return; }
        
        // ✅ ПРОВЕРКА: сохраняем сессию
        _client.SetVssession(vsSession);
        
        _statusText = $"✅ Подключено (VS: {vsSession.Substring(0, 10)}...)";
        StartPolling();
    }

    private void StartPolling()
    {
        Task.Run(async () =>
        {
            File.AppendAllText("/tmp/spider_debug.log", 
                $"[{DateTime.Now:HH:mm:ss}] 🔄 Polling запущен\n");
            
            while (!_pollCts.Token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(3000, _pollCts.Token);  // Каждые 3 секунды
                    
                    File.AppendAllText("/tmp/spider_debug.log", 
                        $"[{DateTime.Now:HH:mm:ss}] 🔍 Poll: чатов={_chats.Count}, активный={_activeChat?.Name ?? "null"}\n");
                    
                    foreach (var chat in _chats)
                    {
                        File.AppendAllText("/tmp/spider_debug.log", 
                            $"[{DateTime.Now:HH:mm:ss}]   📬 Запрос обновлений для чата: {chat.Id}\n");
                        
                        // ✅ ВАЖНО: Передаём chatId явно!
                        var updates = await _client.GetUpdatesAsync(chat.Id);
                        
                        File.AppendAllText("/tmp/spider_debug.log", 
                            $"[{DateTime.Now:HH:mm:ss}]   📭 Получено {updates?.Count ?? 0} обновлений\n");
                        
                        if (updates != null && updates.Count > 0)
                        {
                            foreach (var update in updates)
                            {
                                File.AppendAllText("/tmp/spider_debug.log", 
                                    $"[{DateTime.Now:HH:mm:ss}]     💬 Сообщение: {Encoding.UTF8.GetString(update.Data)}...\n");
                                
                                // ✅ Сохраняем сообщение локально
                                await _localStorage.SaveMessageAsync(
                                    chat.Id,
                                    "remote_user",
                                    "Собеседник",  // ✅ Имя отправителя
                                    Encoding.UTF8.GetString(update.Data) ?? "",
                                    false  // ✅ Не от меня
                                );
                            }
                            
                            // ✅ Если это активный чат — обновляем UI
                            if (_activeChat?.Id == chat.Id)
                            {
                                File.AppendAllText("/tmp/spider_debug.log", 
                                    $"[{DateTime.Now:HH:mm:ss}]   🖥️ Обновляем UI...\n");
                                
                                Application.MainLoop?.Invoke(async () =>
                                {
                                    await LoadMessagesAsync();
                                });
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    File.AppendAllText("/tmp/spider_debug.log", 
                        $"[{DateTime.Now:HH:mm:ss}] ❌ Ошибка polling: {ex.Message}\n");
                }
            }
            
            File.AppendAllText("/tmp/spider_debug.log", 
                $"[{DateTime.Now:HH:mm:ss}] 🛑 Polling остановлен\n");
        });
    }

    private async void OnChatSelected(ListViewItemEventArgs e)
    {
        if (e.Item >= 0 && e.Item < _chats.Count)
        {
            _activeChat = _chats[e.Item];
            _statusText = $"Чат: {_activeChat.Name}";
            if (!string.IsNullOrEmpty(_activeChat.ConnectionString))
                _connectionInfo.Text = $"🔗 {_activeChat.ConnectionString}";
            if (_activeChat.Participants.Count > 0)
                _participantsLabel.Text = $"👥 {_activeChat.Participants.Count} уч.";
            await LoadMessagesAsync();
            LoadParticipantsAsync();
        }
    }

    private async Task LoadMessagesAsync()
    {
        if (_activeChat == null)
        {
            File.AppendAllText("/tmp/spider_debug.log", 
                $"[{DateTime.Now:HH:mm:ss}] ⚠️ LoadMessages: нет активного чата\n");
            return;
        }
        
        File.AppendAllText("/tmp/spider_debug.log", 
            $"[{DateTime.Now:HH:mm:ss}] 📖 Загрузка сообщений для чата: {_activeChat.Id}\n");
        
        var messages = await _localStorage.GetMessagesAsync(_activeChat.Id);
        
        File.AppendAllText("/tmp/spider_debug.log", 
            $"[{DateTime.Now:HH:mm:ss}] 📚 Найдено {messages.Count} сообщений в БД\n");
        
        if (messages.Count > 0)
        {
            _messages.Text = string.Join("\n", messages.Select(m =>
            {
                var time = m.Timestamp.ToString("HH:mm");
                var name = m.IsSentByMe ? "ВЫ" : m.SenderName;
                return $"[{time}] {name}: {Encoding.UTF8.GetString(m.Content)}";
            }));
            
            _messages.CursorPosition = new Point(0, _messages.Text.Length);
            
            File.AppendAllText("/tmp/spider_debug.log", 
                $"[{DateTime.Now:HH:mm:ss}] ✅ UI обновлён\n");
        }
        else
        {
            _messages.Text = "Нет сообщений";
            File.AppendAllText("/tmp/spider_debug.log", 
                $"[{DateTime.Now:HH:mm:ss}] ⚠️ Сообщений нет\n");
        }
    }

    private async void LoadParticipantsAsync()
    {
        if (_activeChat == null) return;
        var participants = await _client.GetChatParticipantsAsync(_activeChat.Id);
        if (participants != null)
        {
            await _localStorage.UpdateParticipantsAsync(_activeChat.Id, participants);
            _activeChat.Participants = participants;
            _participantsLabel.Text = $"👥 {participants.Count} уч. | {string.Join(", ", participants.Take(3))}";
        }
    }

    private async void OnSend()
    {
        if (_activeChat == null || string.IsNullOrWhiteSpace(_input.Text?.ToString())) return;
        var text = _input.Text?.ToString() ?? "";
        _input.Text = "";
        await _localStorage.SaveMessageAsync(_activeChat.Id, _userId, _userId, text, true);
        await LoadMessagesAsync();
        var encrypted = Encoding.UTF8.GetBytes(text);
        var ok = await _client.SendMsgAsync(_activeChat.Id, encrypted);
        _statusText = ok ? "✅" : "❌";
    }

    private void OnInputKey(KeyEventEventArgs e)
    {
        if (e.KeyEvent.Key == Key.Enter) { OnSend(); e.Handled = true; }
    }

    private void OnGlobalKey(KeyEventEventArgs e)
    {
        if (e.KeyEvent.Key == (Key.Q | Key.CtrlMask)) { Application.RequestStop(); e.Handled = true; }
        else if (e.KeyEvent.Key == Key.Esc) { _activeChat = null; _messages.Text = ""; _connectionInfo.Text = ""; _participantsLabel.Text = ""; _chatList.SetFocus(); e.Handled = true; }
        else if (e.KeyEvent.Key == Key.N) { ShowCreateChatDialog(); e.Handled = true; }
        else if (e.KeyEvent.Key == Key.C) { ShowConnectDialog(); e.Handled = true; }
        else if (e.KeyEvent.Key == Key.M) { ShowChatMenu(); e.Handled = true; }
        else if (e.KeyEvent.Key == Key.S) { _searchBox.SetFocus(); e.Handled = true; }
        else if (e.KeyEvent.Key == Key.P) { ShowProfileDialog(); e.Handled = true; }
    }

    private void ShowChatMenu()
    {
        if (_activeChat == null) { _statusText = "❌ Выберите чат"; return; }
        
        var menu = new MenuBar(new MenuBarItem[]
        {
            new MenuBarItem("_Чат", new MenuItem[]
            {
                new MenuItem("_Выйти из чата", "", () => LeaveChat()),
                new MenuItem("_Удалить чат", "", () => DeleteChat()),
                new MenuItem("_Инфо", "", () => ShowChatInfo())
            }),
            new MenuBarItem("_Действия", new MenuItem[]
            {
                new MenuItem("_Обновить", "", () => LoadParticipantsAsync()),
                new MenuItem("_Закрыть", "", () => {})
            })
        });
        
        Add(menu);
        menu.OpenMenu();
    }

    private async void LeaveChat()
    {
        if (_activeChat == null) return;
        _statusText = "⏳ Выход из чата...";
        var ok = await _client.LeaveChatAsync(_activeChat.Id);
        if (ok)
        {
            await _localStorage.DeleteChatAsync(_activeChat.Id);
            _chats.Remove(_activeChat);
            _chatList.SetSource(_chats.Select(c => c.Name).ToList());
            _activeChat = null;
            _messages.Text = "";
            _statusText = "✅ Выход выполнен";
        }
        else { _statusText = "❌ Ошибка выхода"; }
    }

    private async void DeleteChat()
    {
        if (_activeChat == null) return;
        var result = MessageBox.Query("Удалить чат", $"Удалить '{_activeChat.Name}'?", "Да", "Нет");
        if (result == 0)
        {
            await _localStorage.DeleteChatAsync(_activeChat.Id);
            _chats.Remove(_activeChat);
            _chatList.SetSource(_chats.Select(c => c.Name).ToList());
            _activeChat = null;
            _messages.Text = "";
            _statusText = "✅ Чат удалён";
        }
    }

    private void ShowChatInfo()
    {
        if (_activeChat == null) return;
        var info = $"Чат: {_activeChat.Name}\nID: {_activeChat.Id}\nУчастников: {_activeChat.Participants.Count}\nСоздан: {_activeChat.CreatedAt:dd.MM.yyyy HH:mm}";
        MessageBox.Query("Инфо о чате", info, "OK");
    }

    private void ShowCreateChatDialog()
    {
        var dialog = new Dialog(" Новый чат ", 60, 14);
        
        var nameLbl = new Label(" Название: ") { X = 1, Y = 1 };
        var nameFld = new TextField("") { X = 12, Y = 1, Width = 40 };
        
        var descLbl = new Label(" Описание: ") { X = 1, Y = 3 };
        var descFld = new TextField("") { X = 12, Y = 3, Width = 40 };
        
        dialog.Add(nameLbl, nameFld, descLbl, descFld);

        var okBtn = new Button(" Создать ") { X = Pos.Center() - 12, Y = 7, IsDefault = true };
        okBtn.Clicked += async () =>
        {
            var name = nameFld.Text?.ToString();
            var desc = descFld.Text?.ToString();
            
            if (string.IsNullOrWhiteSpace(name))
            {
                _statusText = "❌ Введите название";
                return;
            }
            
            _statusText = "⏳ Создание...";
            
            // ✅ Создаём ChatSettings правильно
            var settings = new ChatSettings(
                name.Trim(),
                desc?.Trim() ?? "",
                new byte[0]  // ✅ Пустой массив для картинки
            );
            
            var response = await _client.CreateChatAsync(settings);
            
            if (response != null && !string.IsNullOrEmpty(response.ChatId))
            {
                var chat = await _localStorage.SaveChatAsync(
                    response.ChatId,
                    name.Trim(),
                    response.ConnectionString
                );
                
                _chats.Insert(0, chat);
                _chatList.SetSource(_chats.Select(c => c.Name).ToList());
                
                _connectionInfo.Text = $"🔗 {response.ConnectionString}";
                _statusText = "✅ Чат создан";
                Application.RequestStop();
            }
            else
            {
                _statusText = "❌ Ошибка создания";
            }
        };

        var cancelBtn = new Button(" Отмена ") { X = Pos.Center() + 2, Y = 7 };
        cancelBtn.Clicked += () => Application.RequestStop();
        dialog.Add(okBtn, cancelBtn);
        Application.Run(dialog);
    }

    private void ShowConnectDialog()
    {
        var dialog = new Dialog(" Подключение к чату ", 60, 12);
        
        var connLbl = new Label(" Connection String: ") { X = 1, Y = 1 };
        var connFld = new TextField("") { X = 1, Y = 2, Width = 50 };
        
        dialog.Add(connLbl, connFld);

        var connectBtn = new Button(" Подключить ") { X = Pos.Center() - 12, Y = 6, Width = 14, IsDefault = true };
        connectBtn.Clicked += async () =>
        {
            var connStr = connFld.Text?.ToString();
            
            if (string.IsNullOrWhiteSpace(connStr))
            {
                _statusText = "❌ Введите connection string";
                return;
            }
            
            // ✅ ПРОВЕРКА: есть ли vsSession
            if (string.IsNullOrEmpty(_client.GetVssession()))
            {
                _statusText = "❌ Нет сессии VS! Перезайдите";
                return;
            }
            
            _statusText = "⏳ Подключение...";
            
            // ✅ ВЫЗОВ connect
            var chatId = await _client.ConnectChatAsync(connStr.Trim());
            
            if (!string.IsNullOrEmpty(chatId))
            {
                // ✅ Сохраняем чат локально
                var chat = await _localStorage.SaveChatAsync(
                    chatId,
                    $"Чат ({chatId.Substring(0, 8)}...)",
                    connStr.Trim()
                );
                
                var existing = _chats.FirstOrDefault(c => c.Id == chatId);
                if (existing == null)
                {
                    _chats.Insert(0, chat);
                    _chatList.SetSource(_chats.Select(c => c.Name).ToList());
                }
                else
                {
                    _activeChat = existing;
                }
                
                _connectionInfo.Text = $"🔗 {connStr.Trim()}";
                _statusText = "✅ Подключено";
                Application.RequestStop();
                
                // ✅ Загружаем сообщения
                await LoadMessagesAsync();
            }
            else
            {
                _statusText = "❌ Ошибка подключения (проверьте VS)";
            }
        };

        var cancelBtn = new Button(" Отмена ") { X = Pos.Center() + 2, Y = 6 };
        cancelBtn.Clicked += () => Application.RequestStop();
        dialog.Add(connectBtn, cancelBtn);
        Application.Run(dialog);
    }

    private void ShowProfileDialog()
    {
        var dialog = new Dialog(" Профиль ", 60, 14);
        var userLbl = new Label(" Имя: ") { X = 1, Y = 1 };
        var userFld = new TextField(_userId) { X = 12, Y = 1, Width = 40 };
        dialog.Add(userLbl, userFld);

        var okBtn = new Button(" Сохранить ") { X = Pos.Center() - 12, Y = 6, IsDefault = true };
        okBtn.Clicked += async () =>
        {
            var newName = userFld.Text?.ToString();
            if (string.IsNullOrWhiteSpace(newName)) { _statusText = "❌ Введите имя"; return; }
            _statusText = "⏳ Сохранение...";
            var ok = await _client.UpdateProfileAsync(newName.Trim());
            _statusText = ok ? "✅ Профиль обновлён" : "❌ Ошибка обновления";
            if (ok) Application.RequestStop();
        };

        var cancelBtn = new Button(" Отмена ") { X = Pos.Center() + 2, Y = 6 };
        cancelBtn.Clicked += () => Application.RequestStop();
        dialog.Add(okBtn, cancelBtn);
        Application.Run(dialog);
    }

    public new void Dispose()
    {
        _pollCts.Cancel();
        _pollCts.Dispose();
        _localStorage.Dispose();
    }
}