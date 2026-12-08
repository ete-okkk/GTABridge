namespace UiMenu
{
    /// <summary>
    /// Diseño del menu. Este archivo lo genera y lo reescribe el diseñador de Windows Forms:
    /// no le agregues logica, va en MenuForm.cs.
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
            this.status = new System.Windows.Forms.Label();
            this.tabs = new System.Windows.Forms.TabControl();
            this.tabPlayer = new System.Windows.Forms.TabPage();
            this.heal = new System.Windows.Forms.Button();
            this.money = new System.Windows.Forms.Button();
            this.wanted = new System.Windows.Forms.Button();
            this.tabWorld = new System.Windows.Forms.TabPage();
            this.noon = new System.Windows.Forms.Button();
            this.night = new System.Windows.Forms.Button();
            this.sunny = new System.Windows.Forms.Button();
            this.rainy = new System.Windows.Forms.Button();
            this.close = new System.Windows.Forms.Button();
            this.tabs.SuspendLayout();
            this.tabPlayer.SuspendLayout();
            this.tabWorld.SuspendLayout();
            this.SuspendLayout();
            //
            // status
            //
            this.status.Font = new System.Drawing.Font("Consolas", 9.75F,
                System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.status.ForeColor = System.Drawing.Color.Gainsboro;
            this.status.Location = new System.Drawing.Point(12, 10);
            this.status.Name = "status";
            this.status.Size = new System.Drawing.Size(300, 46);
            this.status.TabIndex = 0;
            this.status.Text = "...";
            //
            // tabs
            //
            this.tabs.Controls.Add(this.tabPlayer);
            this.tabs.Controls.Add(this.tabWorld);
            this.tabs.Location = new System.Drawing.Point(12, 62);
            this.tabs.Name = "tabs";
            this.tabs.SelectedIndex = 0;
            this.tabs.Size = new System.Drawing.Size(300, 150);
            this.tabs.TabIndex = 1;
            //
            // tabPlayer
            //
            this.tabPlayer.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(24)))),
                ((int)(((byte)(24)))), ((int)(((byte)(24)))));
            this.tabPlayer.Controls.Add(this.heal);
            this.tabPlayer.Controls.Add(this.money);
            this.tabPlayer.Controls.Add(this.wanted);
            this.tabPlayer.Location = new System.Drawing.Point(4, 22);
            this.tabPlayer.Name = "tabPlayer";
            this.tabPlayer.Padding = new System.Windows.Forms.Padding(3);
            this.tabPlayer.Size = new System.Drawing.Size(292, 124);
            this.tabPlayer.TabIndex = 0;
            this.tabPlayer.Text = "Jugador";
            //
            // heal
            //
            this.heal.Location = new System.Drawing.Point(14, 14);
            this.heal.Name = "heal";
            this.heal.Size = new System.Drawing.Size(120, 28);
            this.heal.TabIndex = 0;
            this.heal.Text = "Curar";
            this.heal.UseVisualStyleBackColor = true;
            this.heal.Click += new System.EventHandler(this.heal_Click);
            //
            // money
            //
            this.money.Location = new System.Drawing.Point(14, 50);
            this.money.Name = "money";
            this.money.Size = new System.Drawing.Size(120, 28);
            this.money.TabIndex = 1;
            this.money.Text = "+$1000";
            this.money.UseVisualStyleBackColor = true;
            this.money.Click += new System.EventHandler(this.money_Click);
            //
            // wanted
            //
            this.wanted.Location = new System.Drawing.Point(14, 86);
            this.wanted.Name = "wanted";
            this.wanted.Size = new System.Drawing.Size(120, 28);
            this.wanted.TabIndex = 2;
            this.wanted.Text = "Buscado 0";
            this.wanted.UseVisualStyleBackColor = true;
            this.wanted.Click += new System.EventHandler(this.wanted_Click);
            //
            // tabWorld
            //
            this.tabWorld.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(24)))),
                ((int)(((byte)(24)))), ((int)(((byte)(24)))));
            this.tabWorld.Controls.Add(this.noon);
            this.tabWorld.Controls.Add(this.night);
            this.tabWorld.Controls.Add(this.sunny);
            this.tabWorld.Controls.Add(this.rainy);
            this.tabWorld.Location = new System.Drawing.Point(4, 22);
            this.tabWorld.Name = "tabWorld";
            this.tabWorld.Padding = new System.Windows.Forms.Padding(3);
            this.tabWorld.Size = new System.Drawing.Size(292, 124);
            this.tabWorld.TabIndex = 1;
            this.tabWorld.Text = "Mundo";
            //
            // noon
            //
            this.noon.Location = new System.Drawing.Point(14, 14);
            this.noon.Name = "noon";
            this.noon.Size = new System.Drawing.Size(120, 28);
            this.noon.TabIndex = 0;
            this.noon.Text = "Mediodia";
            this.noon.UseVisualStyleBackColor = true;
            this.noon.Click += new System.EventHandler(this.noon_Click);
            //
            // night
            //
            this.night.Location = new System.Drawing.Point(14, 50);
            this.night.Name = "night";
            this.night.Size = new System.Drawing.Size(120, 28);
            this.night.TabIndex = 1;
            this.night.Text = "Noche";
            this.night.UseVisualStyleBackColor = true;
            this.night.Click += new System.EventHandler(this.night_Click);
            //
            // sunny
            //
            this.sunny.Location = new System.Drawing.Point(144, 14);
            this.sunny.Name = "sunny";
            this.sunny.Size = new System.Drawing.Size(120, 28);
            this.sunny.TabIndex = 2;
            this.sunny.Text = "Soleado";
            this.sunny.UseVisualStyleBackColor = true;
            this.sunny.Click += new System.EventHandler(this.sunny_Click);
            //
            // rainy
            //
            this.rainy.Location = new System.Drawing.Point(144, 50);
            this.rainy.Name = "rainy";
            this.rainy.Size = new System.Drawing.Size(120, 28);
            this.rainy.TabIndex = 3;
            this.rainy.Text = "Lluvia";
            this.rainy.UseVisualStyleBackColor = true;
            this.rainy.Click += new System.EventHandler(this.rainy_Click);
            //
            // close
            //
            this.close.Location = new System.Drawing.Point(12, 220);
            this.close.Name = "close";
            this.close.Size = new System.Drawing.Size(120, 30);
            this.close.TabIndex = 2;
            this.close.Text = "Cerrar (NUM7)";
            this.close.UseVisualStyleBackColor = true;
            this.close.Click += new System.EventHandler(this.close_Click);
            //
            // MenuForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))),
                ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.ClientSize = new System.Drawing.Size(324, 262);
            this.Controls.Add(this.close);
            this.Controls.Add(this.tabs);
            this.Controls.Add(this.status);
            this.ForeColor = System.Drawing.Color.Gainsboro;
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedToolWindow;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "MenuForm";
            this.Text = "GTABridge - menu (NUM7)";
            this.tabs.ResumeLayout(false);
            this.tabPlayer.ResumeLayout(false);
            this.tabWorld.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Label status;
        private System.Windows.Forms.TabControl tabs;
        private System.Windows.Forms.TabPage tabPlayer;
        private System.Windows.Forms.Button heal;
        private System.Windows.Forms.Button money;
        private System.Windows.Forms.Button wanted;
        private System.Windows.Forms.TabPage tabWorld;
        private System.Windows.Forms.Button noon;
        private System.Windows.Forms.Button night;
        private System.Windows.Forms.Button sunny;
        private System.Windows.Forms.Button rainy;
        private System.Windows.Forms.Button close;
    }
}
