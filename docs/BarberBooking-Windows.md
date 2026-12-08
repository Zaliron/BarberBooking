1. Установить (https://www.python.org/downloads/windows/).
2. Установить (https://dotnet.microsoft.com/download/dotnet/8.0).
3. Установить (https://www.postgresql.org/download/windows/)

4. В PowerShell

   ```
   python --version
   dotnet --list-sdks
   Get-Service postgresql-x64-18
   ```

5. 

   ```powershell
   python run_windows.py
   ```

| Администратор | `admin` | `Admin123!` |
| Менеджер | `manager` | `Manager123!` |
| Клиент | `client` | `Client123!` |



6. Run-BarberBooking-Tests.cmd чтобы провести проверку.