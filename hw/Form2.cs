using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace hw
{
    public partial class Form2 : Form
    {
        ball[] balls = new ball[10];

        // 加入 Double Buffer 成員
        BufferedGraphicsContext currentContext;
        BufferedGraphics gBuffer;

        public Form2()
        {
            InitializeComponent();

            // 設定 panel1 的 DoubleBuffered 屬性（反射）
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, panel1, new object[] { true });

            panel1.Paint += panel1_Paint;
            panel1.MouseClick += panel1_MouseClick;
        }

        private void Form2_Load(object sender, EventArgs e)
        {
            label1.Text = "歡迎 " + ((Form1)Owner).textBox1.Text + " 你好";

            for (int i = 0; i < 10; i++)
            {
                int x = 100;
                int y = i * 20 + 30;
                Color c = Color.FromArgb((i * 100) % 256, (i * 50) % 256, (i * 25) % 256);
                balls[i] = new ball(i, x, y, c);
            }
            balls[0] = new ball(0, 260, 120, Color.White); // 白球

            vScrollBar1.Minimum = 1;
            vScrollBar1.Maximum = 31;
            vScrollBar1.Value = 16;

            vScrollBar2.Minimum = 1;
            vScrollBar2.Maximum = 31;
            vScrollBar2.Value = 16;

            label2.Text = "摩擦力（目前值: " + vScrollBar1.Value.ToString() + "）";
            label3.Text = "打擊力（目前值: " + vScrollBar2.Value.ToString() + "）";

            timer1.Interval = 20;

            // 初始化雙緩衝繪圖物件
            currentContext = BufferedGraphicsManager.Current;
            gBuffer = currentContext.Allocate(panel1.CreateGraphics(),
                new Rectangle(0, 0, panel1.Width, panel1.Height));

            panel1.Invalidate();
        }

        private void Form2_FormClosing(object sender, FormClosingEventArgs e)
        {
            this.Owner.Show();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.Hide();
            this.Owner.Show();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            timer1.Enabled = true;
            balls[0].spd = (vScrollBar2.Maximum - vScrollBar2.Value + 1) / 1.0;
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = gBuffer.Graphics;

            // 清除背景
            g.Clear(panel1.BackColor);

            // 畫桌布背景
            g.FillRectangle(Brushes.ForestGreen, 0, 0, panel1.Width, panel1.Height);
            g.DrawRectangle(Pens.LightBlue, 0, 0, panel1.Width - 1, panel1.Height - 1);

            // 畫球
            foreach (var b in balls)
                b.draw(g);

            // 畫球桿
            if (balls[0].spd == 0)
            {
                double ang = balls[0].ang + Math.PI;
                float ax = (float)balls[0].x;
                float ay = (float)balls[0].y;
                float bx = (float)(balls[0].x - 20 * Math.Cos(ang));
                float by = (float)(balls[0].y - 20 * Math.Sin(ang));
                g.DrawLine(Pens.Orange, ax, ay, bx, by);

                Pen pen = new Pen(Color.SaddleBrown, 3);
                g.DrawLine(pen, ax, ay, bx, by);
            }

            // 將畫面送出到裝置
            gBuffer.Render(e.Graphics);
        }

        private void panel1_MouseClick(object sender, MouseEventArgs e)
        {
            double dx = e.X - balls[0].x;
            double dy = e.Y - balls[0].y;
            double angle = Math.Atan2(dy, dx);
            balls[0].setAng(angle);
            panel1.Invalidate();
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            double fr = (vScrollBar1.Maximum - vScrollBar1.Value + 1) / 150.0;
            double spd_sum = 0;

            for (int i = 0; i < 10; i++)
            {
                if (balls[i].spd > 0)
                {
                    balls[i].move(fr);
                    balls[i].rebound(panel1.Width, panel1.Height);
                    spd_sum += balls[i].spd;
                }

                for (int j = i + 1; j < 10; j++)
                {
                    hit(balls[i], balls[j]);
                }
            }

            panel1.Invalidate();
        }

        private void hit(ball b0, ball b1)
        {
            double dx = b1.x - b0.x;
            double dy = b1.y - b0.y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            double minDist = 16;

            if (dist < minDist && dist > 0.01)
            {
                double overlap = 0.5 * (minDist - dist);
                double nx = dx / dist;
                double ny = dy / dist;

                b0.x -= overlap * nx;
                b0.y -= overlap * ny;
                b1.x += overlap * nx;
                b1.y += overlap * ny;

                double v0x = b0.spd * Math.Cos(b0.ang);
                double v0y = b0.spd * Math.Sin(b0.ang);
                double v1x = b1.spd * Math.Cos(b1.ang);
                double v1y = b1.spd * Math.Sin(b1.ang);

                double dvx = v0x - v1x;
                double dvy = v0y - v1y;
                double dot = dvx * nx + dvy * ny;

                if (dot > 0) return;

                double impulse = dot;
                v0x -= impulse * nx;
                v0y -= impulse * ny;
                v1x += impulse * nx;
                v1y += impulse * ny;

                b0.spd = Math.Sqrt(v0x * v0x + v0y * v0y);
                b1.spd = Math.Sqrt(v1x * v1x + v1y * v1y);
                b0.ang = Math.Atan2(v0y, v0x);
                b1.ang = Math.Atan2(v1y, v1x);
            }
        }
    }

    public class ball
    {
        public int id;
        public double x, y;
        public Color c;
        public SolidBrush br;
        public double ang = 0;
        public double spd = 0;

        public ball(int id, double x, double y, Color c)
        {
            this.id = id;
            this.x = x;
            this.y = y;
            this.c = c;
            this.br = new SolidBrush(c);
        }

        public void draw(Graphics g)
        {
            int r = 8;
            g.FillEllipse(br, (float)(x - r), (float)(y - r), r * 2, r * 2);
        }

        public void setAng(double a)
        {
            ang = a;
        }

        public void move(double fr)
        {
            x -= spd * Math.Cos(ang);
            y -= spd * Math.Sin(ang);

            if (spd > 0)
                spd -= fr;
            if (spd < 0.1)
                spd = 0;
        }

        public void rebound(int W, int H)
        {
            int r = 8;

            if (x < r || x > W - r)
            {
                ang = Math.PI - ang;
                if (x < r) x = r;
                if (x > W - r) x = W - r;
            }

            if (y < r || y > H - r)
            {
                ang = -ang;
                if (y < r) y = r;
                if (y > H - r) y = H - r;
            }
        }
    }
}
