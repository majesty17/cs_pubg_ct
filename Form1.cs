using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;


namespace cs_pubg_ct
{
    public partial class Form1 : Form
    {

        // 1. 引入 Windows API
        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vlc);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);



        // 2. 定义热键修饰符和消息常量
        public const int MOD_NONE = 0x0000;
        public const int MOD_ALT = 0x0001;
        public const int MOD_CONTROL = 0x0002;
        public const int MOD_SHIFT = 0x0004;
        public const int MOD_WIN = 0x0008;
        public const int WM_HOTKEY = 0x0312;

        // 定义一个唯一的热键ID
        private const int MY_HOTKEY_ID = 1;


        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // 3. 注册全局热键 (例如: Ctrl + Shift + T)
            // 组合键可以通过按位或(|)连接
            int modifiers = MOD_WIN;
            Keys key = Keys.F12;

            bool isRegistered = RegisterHotKey(this.Handle, MY_HOTKEY_ID, modifiers, (int)key);

            if (isRegistered)
            {
                Console.WriteLine("全局热键 Ctrl+Shift+T 注册成功！");
            }
            else
            {
                MessageBox.Show("热键注册失败，可能被其他程序占用。");
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            UnregisterHotKey(this.Handle, MY_HOTKEY_ID);
        }



        // 4. 捕获系统消息，响应热键
        protected override void WndProc(ref Message m)
        {
            // 判断是否是热键消息
            if (m.Msg == WM_HOTKEY)
            {
                // 判断是否是我们要的那个热键ID
                if (m.WParam.ToInt32() == MY_HOTKEY_ID)
                {
                    // 在这里执行你的热键逻辑
                    // MessageBox.Show("你按下了全局热键：Ctrl + Shift + T !");




                    this.TopMost = !this.TopMost;
                    if (!this.TopMost)
                    {
                        this.WindowState = FormWindowState.Minimized;
                    }
                    else
                    {
                        this.WindowState = FormWindowState.Normal;
                    }

                    StickToBottomRight();
                }
            }
            // 将消息传递给基类处理
            base.WndProc(ref m);
        }


        private void StickToBottomRight()
        {
            // 1. 获取主屏幕的工作区（自动排除任务栏高度）
            var workingArea = Screen.PrimaryScreen.WorkingArea;

            // 2. 计算右下角坐标
            int x = workingArea.Width - this.Width;
            int y = workingArea.Height - this.Height;

            // 3. 设置位置
            this.Location = new System.Drawing.Point(x, y);
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            string ret = await RecognizeRightTopArea(500, 600);
            textBox1.Text = ret;
        }



        public async Task<string> RecognizeRightTopArea(int width, int height)
        {
            if (Screen.PrimaryScreen == null)
            {
                return "";
            }
            // 1. 计算坐标：右上角
            int screenWidth = Screen.PrimaryScreen.Bounds.Width;
            int startX = screenWidth - width;
            int startY = 0;

            // 2. 截屏并保存到内存流
            using (Bitmap bmp = new Bitmap(width, height))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(startX, startY, 0, 0, new Size(width, height));
                }

                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    pictureBox1.Image = bmp;
                    ms.Position = 0;

                    // 3. 将 .NET Stream 转换为 Windows Runtime Stream
                    var decoder = await BitmapDecoder.CreateAsync(ms.AsRandomAccessStream());
                    var softwareBitmap = await decoder.GetSoftwareBitmapAsync();

                    // 4. 调用 Win11 OCR 引擎 (自动识别语言)
                    OcrEngine engine = OcrEngine.TryCreateFromUserProfileLanguages();
                    if (engine != null)
                    {
                        var result = await engine.RecognizeAsync(softwareBitmap);
                        return result.Text; // 返回识别出的整行文字
                    }
                }
            }
            return "OCR Engine 初始化失败";
        }
    }
}
