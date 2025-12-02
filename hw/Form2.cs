using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Button;

namespace hw
{
    public partial class Form2 : Form
    {
        ball[] balls = new ball[10];

        // ＝＝＝ Note 9 用的變數 ＝＝＝
        bool drawDirections = false;     // 是否畫三條方向線
        bool pauseOnHit = false;         // 是否在碰撞後暫停

        // 三條線（A:原方向、B:碰撞後b0、C:碰撞後b1）
        PointF lineA_start, lineA_end;
        PointF lineB_start, lineB_end;
        PointF lineC_start, lineC_end;

        // b0 碰撞前資訊
        double prev_ang_b0 = 0;
        double prev_spd_b0 = 0;

        // Double Buffer
        BufferedGraphicsContext currentContext;
        BufferedGraphics gBuffer;

        public Form2()
        {
            InitializeComponent();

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
            balls[0] = new ball(0, 260, 120, Color.White);  // 白球

            vScrollBar1.Minimum = 1;
            vScrollBar1.Maximum = 31;
            vScrollBar1.Value = 16;

            vScrollBar2.Minimum = 1;
            vScrollBar2.Maximum = 31;
            vScrollBar2.Value = 16;

            label2.Text = "摩擦力（目前值: " + vScrollBar1.Value.ToString() + "）";
            label3.Text = "打擊力（目前值: " + vScrollBar2.Value.ToString() + "）";

            timer1.Interval = 20;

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

            g.Clear(panel1.BackColor);

            g.FillRectangle(Brushes.ForestGreen, 0, 0, panel1.Width, panel1.Height);
            g.DrawRectangle(Pens.LightBlue, 0, 0, panel1.Width - 1, panel1.Height - 1);

            foreach (var b in balls)
                b.draw(g);

            // 畫球桿（白球停時）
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

            // ＝＝＝ Note 9：畫三條方向線 ＝＝＝
            if (drawDirections)
            {
                Pen pA = new Pen(Color.Black, 3);   // 原方向
                Pen pB = new Pen(Color.Yellow, 3);  // b0 碰撞後
                Pen pC = new Pen(Color.Red, 3);     // b1 碰撞後

                pA.EndCap = LineCap.ArrowAnchor;
                pB.EndCap = LineCap.ArrowAnchor;
                pC.EndCap = LineCap.ArrowAnchor;

                g.DrawLine(pA, lineA_start, lineA_end);
                g.DrawLine(pB, lineB_start, lineB_end);
                g.DrawLine(pC, lineC_start, lineC_end);
            }

            gBuffer.Render(e.Graphics);
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void panel1_MouseClick(object sender, MouseEventArgs e)
        {
            // 如果正在畫方向線，點一下要恢復移動
            if (drawDirections)
            {
                drawDirections = false;
                timer1.Start();
                return;
            }

            double dx = e.X - balls[0].x;
            double dy = e.Y - balls[0].y;
            double angle = Math.Atan2(dy, dx);
            balls[0].setAng(angle);
            panel1.Invalidate();
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            double fr = (vScrollBar1.Maximum - vScrollBar1.Value + 1) / 150.0;

            for (int i = 0; i < 10; i++)
            {
                if (balls[i].spd > 0)
                {
                    balls[i].move(fr);
                    balls[i].rebound(panel1.Width, panel1.Height);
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
                // 記錄碰撞前 b0 的方向線
                prev_ang_b0 = b0.ang;
                prev_spd_b0 = b0.spd;

                // 拉回接觸點
                double overlap = 0.5 * (minDist - dist);
                double nx = dx / dist;
                double ny = dy / dist;

                b0.x -= overlap * nx;
                b0.y -= overlap * ny;
                b1.x += overlap * nx;
                b1.y += overlap * ny;

                // 計算速度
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

                // ＝＝＝ Note 9：碰撞後暫停並畫三條線 ＝＝＝
                if (checkBox1.Checked)
                {
                    drawDirections = true;
                    timer1.Stop();

                    // A: b0 原方向（黑）
                    lineA_start = new PointF((float)b0.x, (float)b0.y);
                    lineA_end = new PointF(
                        (float)(b0.x + 5 * prev_spd_b0 * Math.Cos(prev_ang_b0)),
                        (float)(b0.y + 5 * prev_spd_b0 * Math.Sin(prev_ang_b0)));

                    // B: b0 碰撞後（黃）
                    lineB_start = new PointF((float)b0.x, (float)b0.y);
                    lineB_end = new PointF(
                        (float)(b0.x + 5 * b0.spd * Math.Cos(b0.ang)),
                        (float)(b0.y + 5 * b0.spd * Math.Sin(b0.ang)));

                    // C: b1 碰撞後（紅）
                    lineC_start = new PointF((float)b1.x, (float)b1.y);
                    lineC_end = new PointF(
                        (float)(b1.x + 5 * b1.spd * Math.Cos(b1.ang)),
                        (float)(b1.y + 5 * b1.spd * Math.Sin(b1.ang)));

                    panel1.Invalidate();
                }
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
