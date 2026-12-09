namespace UiMenu
{
    /// <summary>
    /// Diseño del menu. Este archivo lo genera y lo reescribe el diseñador de Windows Forms:
    /// no le agregues logica, va en MenuForm.cs.
    ///
    /// <para>
    /// Las "pestañas" son dos botones planos que muestran y ocultan dos paneles. Un
    /// <see cref="System.Windows.Forms.TabControl"/> dibuja su marco y su franja con el tema de
    /// Windows, y en un formulario oscuro queda una linea clara que no hay forma limpia de quitar.
    /// </para>
    /// </summary>
    partial class MenuForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();

            base.Dispose(disposing);
        }

        #region Codigo generado por el Diseñador de Windows Forms

        private void InitializeComponent()
        {
            this.statusPanel = new System.Windows.Forms.Panel();
            this.status = new System.Windows.Forms.Label();
            this.tabPlayer = new System.Windows.Forms.Button();
            this.tabWorld = new System.Windows.Forms.Button();
            this.pagePlayer = new System.Windows.Forms.Panel();
            this.heal = new System.Windows.Forms.Button();
            this.money = new System.Windows.Forms.Button();
            this.wanted = new System.Windows.Forms.Button();
            this.pageWorld = new System.Windows.Forms.Panel();
            this.noon = new System.Windows.Forms.Button();
            this.night = new System.Windows.Forms.Button();
            this.sunny = new System.Windows.Forms.Button();
            this.rainy = new System.Windows.Forms.Button();
            this.close = new System.Windows.Forms.Button();
            this.hint = new System.Windows.Forms.Label();
            this.accentBar = new System.Windows.Forms.Panel();
            this.statusPanel.SuspendLayout();
            this.pagePlayer.SuspendLayout();
            this.pageWorld.SuspendLayout();
            this.SuspendLayout();
            //
            // statusPanel
            //
            this.statusPanel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))),
                ((int)(((byte)(27)))), ((int)(((byte)(27)))));
            this.statusPanel.Controls.Add(this.status);
            this.statusPanel.Location = new System.Drawing.Point(14, 14);
            this.statusPanel.Name = "statusPanel";
            this.statusPanel.Size = new System.Drawing.Size(312, 56);
            this.statusPanel.TabIndex = 0;
            //
            // status
            //
            this.status.Dock = System.Windows.Forms.DockStyle.Fill;
            this.status.AutoSize = false;
            this.status.Font = new System.Drawing.Font("Consolas", 9.75F,
                System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.status.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(214)))),
                ((int)(((byte)(210)))), ((int)(((byte)(196)))));
            this.status.Location = new System.Drawing.Point(0, 0);
            this.status.Name = "status";
            this.status.Padding = new System.Windows.Forms.Padding(10, 7, 10, 7);
            this.status.Size = new System.Drawing.Size(312, 56);
            this.status.TabIndex = 0;
            this.status.Text = "vida ---   chaleco ---   $---\r\n--:--   buscado ---   ---";
            //
            // tabPlayer
            //
            this.tabPlayer.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))),
                ((int)(((byte)(22)))), ((int)(((byte)(22)))));
            this.tabPlayer.Cursor = System.Windows.Forms.Cursors.Hand;
            this.tabPlayer.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(40)))),
                ((int)(((byte)(40)))), ((int)(((byte)(40)))));
            this.tabPlayer.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(40)))),
                ((int)(((byte)(40)))), ((int)(((byte)(40)))));
            this.tabPlayer.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))),
                ((int)(((byte)(30)))), ((int)(((byte)(30)))));
            this.tabPlayer.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.tabPlayer.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold,
                System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tabPlayer.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))),
                ((int)(((byte)(180)))), ((int)(((byte)(80)))));
            this.tabPlayer.Location = new System.Drawing.Point(14, 78);
            this.tabPlayer.Name = "tabPlayer";
            this.tabPlayer.Size = new System.Drawing.Size(152, 30);
            this.tabPlayer.TabIndex = 1;
            this.tabPlayer.Text = "Jugador";
            this.tabPlayer.UseVisualStyleBackColor = false;
            this.tabPlayer.Click += new System.EventHandler(this.tabPlayer_Click);
            //
            // tabWorld
            //
            this.tabWorld.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(18)))),
                ((int)(((byte)(18)))), ((int)(((byte)(18)))));
            this.tabWorld.Cursor = System.Windows.Forms.Cursors.Hand;
            this.tabWorld.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(40)))),
                ((int)(((byte)(40)))), ((int)(((byte)(40)))));
            this.tabWorld.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(40)))),
                ((int)(((byte)(40)))), ((int)(((byte)(40)))));
            this.tabWorld.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))),
                ((int)(((byte)(30)))), ((int)(((byte)(30)))));
            this.tabWorld.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.tabWorld.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold,
                System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tabWorld.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))),
                ((int)(((byte)(150)))), ((int)(((byte)(150)))));
            this.tabWorld.Location = new System.Drawing.Point(174, 78);
            this.tabWorld.Name = "tabWorld";
            this.tabWorld.Size = new System.Drawing.Size(152, 30);
            this.tabWorld.TabIndex = 2;
            this.tabWorld.Text = "Mundo";
            this.tabWorld.UseVisualStyleBackColor = false;
            this.tabWorld.Click += new System.EventHandler(this.tabWorld_Click);
            //
            // pagePlayer
            //
            this.pagePlayer.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))),
                ((int)(((byte)(22)))), ((int)(((byte)(22)))));
            this.pagePlayer.Controls.Add(this.heal);
            this.pagePlayer.Controls.Add(this.money);
            this.pagePlayer.Controls.Add(this.wanted);
            this.pagePlayer.Location = new System.Drawing.Point(14, 110);
            this.pagePlayer.Name = "pagePlayer";
            this.pagePlayer.Size = new System.Drawing.Size(312, 100);
            this.pagePlayer.TabIndex = 3;
            //
            // heal
            //
            this.heal.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))),
                ((int)(((byte)(36)))), ((int)(((byte)(36)))));
            this.heal.Cursor = System.Windows.Forms.Cursors.Hand;
            this.heal.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(58)))),
                ((int)(((byte)(58)))), ((int)(((byte)(58)))));
            this.heal.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(56)))),
                ((int)(((byte)(56)))), ((int)(((byte)(56)))));
            this.heal.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))),
                ((int)(((byte)(46)))), ((int)(((byte)(46)))));
            this.heal.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.heal.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.heal.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(230)))),
                ((int)(((byte)(225)))), ((int)(((byte)(211)))));
            this.heal.Location = new System.Drawing.Point(14, 16);
            this.heal.Name = "heal";
            this.heal.Size = new System.Drawing.Size(140, 30);
            this.heal.TabIndex = 0;
            this.heal.Text = "Curar";
            this.heal.UseVisualStyleBackColor = false;
            this.heal.Click += new System.EventHandler(this.heal_Click);
            //
            // money
            //
            this.money.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))),
                ((int)(((byte)(36)))), ((int)(((byte)(36)))));
            this.money.Cursor = System.Windows.Forms.Cursors.Hand;
            this.money.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(58)))),
                ((int)(((byte)(58)))), ((int)(((byte)(58)))));
            this.money.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(56)))),
                ((int)(((byte)(56)))), ((int)(((byte)(56)))));
            this.money.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))),
                ((int)(((byte)(46)))), ((int)(((byte)(46)))));
            this.money.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.money.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.money.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(230)))),
                ((int)(((byte)(225)))), ((int)(((byte)(211)))));
            this.money.Location = new System.Drawing.Point(168, 16);
            this.money.Name = "money";
            this.money.Size = new System.Drawing.Size(140, 30);
            this.money.TabIndex = 1;
            this.money.Text = "+$1000";
            this.money.UseVisualStyleBackColor = false;
            this.money.Click += new System.EventHandler(this.money_Click);
            //
            // wanted
            //
            this.wanted.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))),
                ((int)(((byte)(36)))), ((int)(((byte)(36)))));
            this.wanted.Cursor = System.Windows.Forms.Cursors.Hand;
            this.wanted.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(58)))),
                ((int)(((byte)(58)))), ((int)(((byte)(58)))));
            this.wanted.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(56)))),
                ((int)(((byte)(56)))), ((int)(((byte)(56)))));
            this.wanted.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))),
                ((int)(((byte)(46)))), ((int)(((byte)(46)))));
            this.wanted.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.wanted.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.wanted.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(230)))),
                ((int)(((byte)(225)))), ((int)(((byte)(211)))));
            this.wanted.Location = new System.Drawing.Point(14, 58);
            this.wanted.Name = "wanted";
            this.wanted.Size = new System.Drawing.Size(140, 30);
            this.wanted.TabIndex = 2;
            this.wanted.Text = "Buscado 0";
            this.wanted.UseVisualStyleBackColor = false;
            this.wanted.Click += new System.EventHandler(this.wanted_Click);
            //
            // pageWorld
            //
            this.pageWorld.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))),
                ((int)(((byte)(22)))), ((int)(((byte)(22)))));
            this.pageWorld.Controls.Add(this.noon);
            this.pageWorld.Controls.Add(this.night);
            this.pageWorld.Controls.Add(this.sunny);
            this.pageWorld.Controls.Add(this.rainy);
            this.pageWorld.Location = new System.Drawing.Point(14, 110);
            this.pageWorld.Name = "pageWorld";
            this.pageWorld.Size = new System.Drawing.Size(312, 100);
            this.pageWorld.TabIndex = 4;
            this.pageWorld.Visible = false;
            //
            // noon
            //
            this.noon.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))),
                ((int)(((byte)(36)))), ((int)(((byte)(36)))));
            this.noon.Cursor = System.Windows.Forms.Cursors.Hand;
            this.noon.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(58)))),
                ((int)(((byte)(58)))), ((int)(((byte)(58)))));
            this.noon.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(56)))),
                ((int)(((byte)(56)))), ((int)(((byte)(56)))));
            this.noon.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))),
                ((int)(((byte)(46)))), ((int)(((byte)(46)))));
            this.noon.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.noon.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.noon.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(230)))),
                ((int)(((byte)(225)))), ((int)(((byte)(211)))));
            this.noon.Location = new System.Drawing.Point(14, 16);
            this.noon.Name = "noon";
            this.noon.Size = new System.Drawing.Size(140, 30);
            this.noon.TabIndex = 0;
            this.noon.Text = "Mediodia";
            this.noon.UseVisualStyleBackColor = false;
            this.noon.Click += new System.EventHandler(this.noon_Click);
            //
            // night
            //
            this.night.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))),
                ((int)(((byte)(36)))), ((int)(((byte)(36)))));
            this.night.Cursor = System.Windows.Forms.Cursors.Hand;
            this.night.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(58)))),
                ((int)(((byte)(58)))), ((int)(((byte)(58)))));
            this.night.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(56)))),
                ((int)(((byte)(56)))), ((int)(((byte)(56)))));
            this.night.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))),
                ((int)(((byte)(46)))), ((int)(((byte)(46)))));
            this.night.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.night.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.night.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(230)))),
                ((int)(((byte)(225)))), ((int)(((byte)(211)))));
            this.night.Location = new System.Drawing.Point(168, 16);
            this.night.Name = "night";
            this.night.Size = new System.Drawing.Size(140, 30);
            this.night.TabIndex = 1;
            this.night.Text = "Noche";
            this.night.UseVisualStyleBackColor = false;
            this.night.Click += new System.EventHandler(this.night_Click);
            //
            // sunny
            //
            this.sunny.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))),
                ((int)(((byte)(36)))), ((int)(((byte)(36)))));
            this.sunny.Cursor = System.Windows.Forms.Cursors.Hand;
            this.sunny.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(58)))),
                ((int)(((byte)(58)))), ((int)(((byte)(58)))));
            this.sunny.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(56)))),
                ((int)(((byte)(56)))), ((int)(((byte)(56)))));
            this.sunny.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))),
                ((int)(((byte)(46)))), ((int)(((byte)(46)))));
            this.sunny.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.sunny.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.sunny.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(230)))),
                ((int)(((byte)(225)))), ((int)(((byte)(211)))));
            this.sunny.Location = new System.Drawing.Point(14, 58);
            this.sunny.Name = "sunny";
            this.sunny.Size = new System.Drawing.Size(140, 30);
            this.sunny.TabIndex = 2;
            this.sunny.Text = "Soleado";
            this.sunny.UseVisualStyleBackColor = false;
            this.sunny.Click += new System.EventHandler(this.sunny_Click);
            //
            // rainy
            //
            this.rainy.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))),
                ((int)(((byte)(36)))), ((int)(((byte)(36)))));
            this.rainy.Cursor = System.Windows.Forms.Cursors.Hand;
            this.rainy.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(58)))),
                ((int)(((byte)(58)))), ((int)(((byte)(58)))));
            this.rainy.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(56)))),
                ((int)(((byte)(56)))), ((int)(((byte)(56)))));
            this.rainy.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))),
                ((int)(((byte)(46)))), ((int)(((byte)(46)))));
            this.rainy.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.rainy.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.rainy.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(230)))),
                ((int)(((byte)(225)))), ((int)(((byte)(211)))));
            this.rainy.Location = new System.Drawing.Point(168, 58);
            this.rainy.Name = "rainy";
            this.rainy.Size = new System.Drawing.Size(140, 30);
            this.rainy.TabIndex = 3;
            this.rainy.Text = "Lluvia";
            this.rainy.UseVisualStyleBackColor = false;
            this.rainy.Click += new System.EventHandler(this.rainy_Click);
            //
            // close
            //
            this.close.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))),
                ((int)(((byte)(28)))), ((int)(((byte)(16)))));
            this.close.Cursor = System.Windows.Forms.Cursors.Hand;
            this.close.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(110)))),
                ((int)(((byte)(86)))), ((int)(((byte)(32)))));
            this.close.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))),
                ((int)(((byte)(48)))), ((int)(((byte)(20)))));
            this.close.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))),
                ((int)(((byte)(39)))), ((int)(((byte)(18)))));
            this.close.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.close.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold,
                System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.close.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))),
                ((int)(((byte)(192)))), ((int)(((byte)(96)))));
            this.close.Location = new System.Drawing.Point(206, 222);
            this.close.Name = "close";
            this.close.Size = new System.Drawing.Size(120, 32);
            this.close.TabIndex = 5;
            this.close.Text = "Cerrar (NUM7)";
            this.close.UseVisualStyleBackColor = false;
            this.close.Click += new System.EventHandler(this.close_Click);
            //
            // hint
            //
            this.hint.AutoSize = true;
            this.hint.Font = new System.Drawing.Font("Segoe UI", 8.25F,
                System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.hint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(122)))),
                ((int)(((byte)(122)))), ((int)(((byte)(122)))));
            this.hint.Location = new System.Drawing.Point(16, 234);
            this.hint.Name = "hint";
            this.hint.Size = new System.Drawing.Size(120, 13);
            this.hint.TabIndex = 6;
            this.hint.Text = "NUM7 abre y cierra";
            //
            // accentBar
            //
            this.accentBar.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))),
                ((int)(((byte)(180)))), ((int)(((byte)(80)))));
            this.accentBar.Location = new System.Drawing.Point(14, 108);
            this.accentBar.Name = "accentBar";
            this.accentBar.Size = new System.Drawing.Size(152, 2);
            this.accentBar.TabIndex = 7;
            //
            // MenuForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(18)))),
                ((int)(((byte)(18)))), ((int)(((byte)(18)))));
            this.ClientSize = new System.Drawing.Size(340, 270);
            this.Controls.Add(this.hint);
            this.Controls.Add(this.close);
            this.Controls.Add(this.pageWorld);
            this.Controls.Add(this.pagePlayer);
            this.Controls.Add(this.tabWorld);
            this.Controls.Add(this.tabPlayer);
            this.Controls.Add(this.accentBar);
            this.Controls.Add(this.statusPanel);
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(230)))),
                ((int)(((byte)(225)))), ((int)(((byte)(211)))));
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedToolWindow;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "MenuForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.Manual;
            this.Text = "GTABridge - menu (NUM7)";
            this.TopMost = true;
            this.statusPanel.ResumeLayout(false);
            this.pagePlayer.ResumeLayout(false);
            this.pageWorld.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Panel statusPanel;
        private System.Windows.Forms.Label status;
        private System.Windows.Forms.Button tabPlayer;
        private System.Windows.Forms.Button tabWorld;
        private System.Windows.Forms.Panel pagePlayer;
        private System.Windows.Forms.Button heal;
        private System.Windows.Forms.Button money;
        private System.Windows.Forms.Button wanted;
        private System.Windows.Forms.Panel pageWorld;
        private System.Windows.Forms.Button noon;
        private System.Windows.Forms.Button night;
        private System.Windows.Forms.Button sunny;
        private System.Windows.Forms.Button rainy;
        private System.Windows.Forms.Button close;
        private System.Windows.Forms.Label hint;
        private System.Windows.Forms.Panel accentBar;
    }
}
