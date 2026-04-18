/*
 * Created by SharpDevelop.
 * User: (c)Airrr(r)
 * Date: 09.03.2026
 * Time: 20:12
 * 
 */
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading;
using System.ComponentModel;
using System.Threading.Tasks;
using System.IO;


namespace Snow3D
{
	/// <summary>
	/// Interaction logic for Window1.xaml
	/// </summary>
	public partial class Window1 : Window
	{
		
		readonly BackgroundWorker worker = new BackgroundWorker();
		readonly Random rnd = new Random(Guid.NewGuid().GetHashCode());
		WriteableBitmap wb;
		
		const int SZ = 148;
		const int width = SZ + SZ / 2;
		//*1.5 without float
		const int height = SZ + SZ / 2;

		float angle1 = 4f;
		float angle2 = 3.6f;
		float ang1 = 0, ang2 = 0;
		const int angle_mult = 1000;
		float zoom;
		const float defZoom = 10;
		
		byte r = 0, g = 0, b = 0;
		byte[,,] huge = new byte[SZ + 2, SZ + 2, SZ + 2];
		byte[,,][] colors = new byte[SZ + 2, SZ + 2, SZ + 2][];

		int max_dots = 0;
		long dot_fall = 0;
		long dot_static = 0;
		
		int frameN = 0;
		DateTime lastT = DateTime.Now;
		double fps = 0;
		
		bool isDragging = false;
		Point lastMousePos;
		int offsetX = 0;
		int offsetY = 0;
		bool isRotating = false;
		
	
		const string path = "scene.txt";
		//scene file
		
			
		
		public Window1()
		{

			worker.DoWork += Worker_DoWork;
			worker.RunWorkerCompleted += Worker_RunWorkerCompleted;
			worker.WorkerSupportsCancellation = true;
			wb = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
			
			InitializeComponent();
			
			image1.Source = wb;
			image1.Stretch = Stretch.Fill; // Uniform
			
			image1.MouseLeftButtonDown += image1_MouseLeftButtonDown;
			image1.MouseLeftButtonUp += image1_MouseLeftButtonUp;
			image1.MouseMove += image1_MouseMove;
			
			image1.MouseWheel += image1_wheel;
			
			image1.MouseRightButtonDown += image1_MouseRightButtonDown;
			image1.MouseRightButtonUp += image1_MouseRightButtonUp;
			image1.MouseMove += image1_MouseMove;
			
			
			zoom = (float)slider_zoom.Value;
			ang1 = (float)slider_rot1.Value / angle_mult;
			ang2 = (float)slider_rot2.Value / angle_mult;
			max_dots = (int)slider_dots.Value;
			
			
			for (int i = 0; i < SZ + 2; i++)             //fill all 0
				for (int j = 0; j < SZ + 2; j++)         //
					for (int k = 0; k < SZ + 2; k++) {
						huge[i, j, k] = 0;
					}	
			
			for (int i = 0; i < SZ + 2; i++)             //fill floor @ level 1
			    for (int k = 0; k < SZ + 2; k++) {
					huge[i, 1, k] = 2;
				}
			
			for (int i = 0; i < SZ + 2; i++)             //fill walls
			    for (int k = 0; k < SZ + 2; k++) {
					huge[0, i, k] = 2;                   //L
					huge[SZ + 1, i, k] = 2;              //R
					huge[k, i, 0] = 2;                   //F
					huge[k, i, SZ + 1] = 2;              //B
				}
			
			if (checkbox_smooth.IsChecked == true)
				RenderOptions.SetBitmapScalingMode(image1, BitmapScalingMode.HighQuality);
			//RenderOptions.SetBitmapScalingMode(image1, BitmapScalingMode.Linear);
			//RenderOptions.SetBitmapScalingMode(image1, BitmapScalingMode.Fant);
			//RenderOptions.SetBitmapScalingMode(image1, BitmapScalingMode.LowQuality);
				else
				RenderOptions.SetBitmapScalingMode(image1, BitmapScalingMode.NearestNeighbor);  //pixelized
				


		}
		
		
		
		

		
		
		
		void button_start_Click(object sender, RoutedEventArgs e)         //LOAD
		{
			offsetX = 0;
			offsetY = 0;
			//load scene!!!
			using (StreamReader reader = new StreamReader(path)) {
				string line;
				while ((line = reader.ReadLine()) != null) {
					string trimmed = line.Trim();
					if (trimmed.StartsWith("#") || string.IsNullOrEmpty(trimmed))
						continue;

					string[] parts = trimmed.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

					if (parts.Length < 4)
						continue;

					byte x, y, z;
					if (!byte.TryParse(parts[0], out x))
						continue;
					if (!byte.TryParse(parts[1], out y))
						continue;
					if (!byte.TryParse(parts[2], out z))
						continue;
                
					string color = parts[3];
					r = Convert.ToByte(color.Substring(0, 2), 16);
					g = Convert.ToByte(color.Substring(2, 2), 16);
					b = Convert.ToByte(color.Substring(4, 2), 16);

					huge[SZ + 1 - x, z, y] = 3;                               //other  z-y order, as loaded from GOXEL editor
					colors[SZ + 1 - x, z, y] = new byte[] { r, g, b };        //and reverse X

				}
			}
			//load scene!!!
			
			
			if (worker.IsBusy)            //stop
				worker.CancelAsync();
			Thread.Sleep(100);
			if (!worker.IsBusy)           //start
				worker.RunWorkerAsync();
			

		}
		
		
		
		
	
		
		

		
		
		
		
	



		private void Worker_DoWork(object sender, DoWorkEventArgs e)
		{
			dot_fall = 0;
			dot_static = 0;

			for (int i = 2; i < SZ; i++)              //
				for (int j = 2; j < SZ; j++)          //
					for (int k = 2; k < SZ; k++) {
				
						if (huge[i, j, k] == 1) {       //falling dot found 
							
							bool done = false;
							
							if (huge[i, j - 1, k] == 0 && huge[i, j - 2, k] == 0 && (rnd.Next(2) == 0)) {   //2 free below; 50/50
								huge[i, j, k] = 0;
								huge[i, j - 2, k] = 1;
								done = true;
							}
							
							if (huge[i, j - 1, k] == 0 && done == false) {          //1 free below
								huge[i, j, k] = 0;
								huge[i, j - 1, k] = 1;
								done = true;
							}
							

							if (huge[i + 1, j - 1, k] == 0 && huge[i + 1, j, k] == 0 && done == false) {  //bellow occupied, check side down and side near
								huge[i, j, k] = 0;
								huge[i + 1, j, k] = 1;
								done = true;
							}
							if (huge[i - 1, j - 1, k] == 0 && huge[i - 1, j, k] == 0 && done == false) {
								huge[i, j, k] = 0;
								huge[i - 1, j, k] = 1;
								done = true;
							}
							if (huge[i, j - 1, k + 1] == 0 && huge[i, j, k + 1] == 0 && done == false) {
								huge[i, j, k] = 0;
								huge[i, j, k + 1] = 1;
								done = true;
							}
							if (huge[i, j - 1, k - 1] == 0 && huge[i, j, k - 1] == 0 && done == false) {
								huge[i, j, k] = 0;
								huge[i, j, k - 1] = 1;
								done = true;
							}	
							
							
							if (done == false) {                           //if nothing of above
								huge[i, j, k] = 2;                         //turn to static
								if (dot_fall < max_dots) {
									int nx = rnd.Next(3, SZ - 1);          // incl min to excl max
									int nz = rnd.Next(3, SZ - 1);
									huge[nx, SZ - 1, nz] = 1;              //renew
								}
								done = true;
							}

							dot_fall++;

						}                     //falling dot found   END
						
							
			
					}
			
			
			if (dot_fall < max_dots) {            //add dots slowly if needed
				int nx = rnd.Next(3, SZ - 1);
				int nz = rnd.Next(3, SZ - 1);
				huge[nx, SZ - 1, nz] = 1;
			}
		
			

		}



		
		
		
		
		
		

		
		
		
		
		private void Worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
		{
			
			float c1 = (float)Math.Cos(angle1);
			float s1 = (float)Math.Sin(angle1);
			float c2 = (float)Math.Cos(angle2);
			float s2 = (float)Math.Sin(angle2);
			
			const int SZ2 = SZ / 2;                //to rotate around center
			const int cx = width >> 1;             //  /2
			const int cy = height >> 1;

			wb.Lock();
			
			//IntPtr pBackBuffer = wb.BackBuffer;
			int stride = wb.BackBufferStride;
				
			unsafe {
				
				byte* ptr = (byte*)wb.BackBuffer;

				//clear!!!
				Parallel.For(0, height, y => {
					byte* row = ptr + y * stride;
					for (int x = 0; x < width; x++) {
						row[x * 4 + 0] = 0;
						row[x * 4 + 1] = 0;
						row[x * 4 + 2] = 0;
						row[x * 4 + 3] = 255;
					}
				});
				
				float[] zBuffer = new float[width * height];
				zBuffer[0] = float.MaxValue;
				for (int i = 1; i < zBuffer.Length; i *= 2) {
					Array.Copy(zBuffer, 0, zBuffer, i, Math.Min(i, zBuffer.Length - i));
				}
				
				//clear!!!


				Parallel.For(2, SZ, i => {
					float fi = i - SZ2;
					for (int j = 2; j < SZ; j++) {
						float fj = j - SZ2;
						for (int k = 2; k < SZ; k++) {

							if (huge[i, j, k] > 0) {               //render all except 0
								float fk = k - SZ2;

								float xx = fi * c1 - fk * s1;      //first rotation
								float zz = fi * s1 + fk * c1;
								float yy = fj * c2 - zz * s2;      //second
								float zz2 = fj * s2 + zz * c2;

								int x = (int)(xx * zoom / 10 - 0.05) + cx + offsetX;
								int y = (int)(yy * zoom / 10 - 0.05) + cy + offsetY;
								
								if (x >= 0 && x < width && y >= 0 && y < height) {

									int idx = y * width + x;
            
									if (zz2 < zBuffer[idx]) {
										zBuffer[idx] = zz2;

										byte* pixel = ptr + y * stride + x * 4;
											
										if (huge[i, j, k] == 1) {            // falling
											pixel[0] = 255; // B
											pixel[1] = 255; // G
											pixel[2] = 255; // R
											pixel[3] = 255; // A
										}
										if (huge[i, j, k] == 2) {            // static
											pixel[0] = 255; // B
											pixel[1] = 255; // G
											pixel[2] = 180; // R
											pixel[3] = 255; // A
											dot_static++;
										}
										if (huge[i, j, k] == 3) {            // colored scene
											byte[] color = colors[i, j, k];
											pixel[0] = color[2]; // B
											pixel[1] = color[1]; // G
											pixel[2] = color[0]; // R
											pixel[3] = 255;      // A
										}
											
											
									}
								}

								
								
							}    // render all except 0   END
							
		
						}
					}
				});
				
				
			}    // UNSAFE   END
			
			wb.AddDirtyRect(new Int32Rect(0, 0, width, height));
			wb.Unlock();
			
			frameN++;
			TimeSpan elapsed = DateTime.Now - lastT;
			if (elapsed.TotalSeconds >= 1.0) {             //per second
				fps = frameN / elapsed.TotalSeconds;
				label_fps.Content = fps;
				frameN = 0;
				lastT = DateTime.Now;
				
				if (checkbox_smooth.IsChecked == true)
					RenderOptions.SetBitmapScalingMode(image1, BitmapScalingMode.HighQuality);
				else
					RenderOptions.SetBitmapScalingMode(image1, BitmapScalingMode.NearestNeighbor);  //pixelized

			}
			
			label_fall.Content = dot_fall;
			label_static.Content = dot_static;
			angle1 = angle1 + ang1;
			angle2 = angle2 + ang2;
			worker.RunWorkerAsync();		//restart
		}
		
		
		
		
		
		
		void image1_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
		{
			isRotating = true;
			lastMousePos = e.GetPosition(image1);
			image1.CaptureMouse();
		}
		void image1_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
		{
			isRotating = false;
			image1.ReleaseMouseCapture();
		}
		
		
		void image1_MouseRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
		{
			isDragging = true;
			lastMousePos = e.GetPosition(image1);
			image1.CaptureMouse();
		}
		void image1_MouseRightButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
		{
			isDragging = false;
			image1.ReleaseMouseCapture();
		}
		
		
		void image1_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
		{
			if (isDragging == true) {
				Point currentPos = e.GetPosition(image1);
				double dx = currentPos.X - lastMousePos.X;
				double dy = currentPos.Y - lastMousePos.Y;
				offsetX += (int)dx / 2;
				offsetY += (int)dy / 2;
				lastMousePos = currentPos;
			}
			if (isRotating == true) {
				Point currentPos = e.GetPosition(image1);
				double dx = lastMousePos.X - currentPos.X;
				double dy = currentPos.Y - lastMousePos.Y;
				angle1 = angle1 + (float)dx / 100;
				angle2 = angle2 + (float)dy / 100;
				lastMousePos = currentPos;
			}
		}

		void image1_wheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
		{
			if (e.Delta > 0) {
				zoom = zoom + 0.33f;
			} else {
				zoom = zoom - 0.33f;
			}
		}
		
		
		



		
		
		
		
		
		
		
		
		
		
		void slider_rot1_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
		{
			ang1 = (float)slider_rot1.Value / angle_mult;
			slider_rot1.ToolTip = angle1;
		}
		void slider_rot2_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
		{
			ang2 = (float)slider_rot2.Value / angle_mult;
			slider_rot2.ToolTip = angle2;
		}
		void slider_zoom_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
		{
			zoom = (int)slider_zoom.Value;
			slider_zoom.ToolTip = zoom;
		}
		void but_x_Click(object sender, RoutedEventArgs e)
		{
			slider_rot1.Value = 0;
		}
		void but_y_Click(object sender, RoutedEventArgs e)
		{
			slider_rot2.Value = 0;
		}
		void slider_dots_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
		{
			max_dots = (int)slider_dots.Value;
			slider_dots.ToolTip = max_dots;
		}
		void button_view1_Click(object sender, RoutedEventArgs e)
		{
			slider_rot1.Value = 0;
			slider_rot2.Value = 0;
			angle1 = 0;
			angle2 = (float)Math.PI;
			zoom = defZoom;
		}
		void button_view2_Click(object sender, RoutedEventArgs e)
		{
			slider_rot1.Value = 0;
			slider_rot2.Value = 0;
			angle1 = (float)Math.PI / 2;
			angle2 = (float)Math.PI;
			zoom = defZoom;
		}
		void button_view3_Click(object sender, RoutedEventArgs e)
		{
			slider_rot1.Value = 0;
			slider_rot2.Value = 0;
			angle1 = (float)Math.PI;
			angle2 = (float)Math.PI;
			zoom = defZoom;
		}
		void button_view4_Click(object sender, RoutedEventArgs e)
		{
			slider_rot1.Value = 0;
			slider_rot2.Value = 0;
			angle1 = (float)Math.PI + (float)Math.PI / 2;
			angle2 = (float)Math.PI;
			zoom = defZoom;
		}
		void button_viewup_Click(object sender, RoutedEventArgs e)
		{
			slider_rot1.Value = 0;
			slider_rot2.Value = 0;
			angle1 = (float)Math.PI / 2;
			angle2 = (float)Math.PI * 1.5f;
		}
		void button_about_Click(object sender, RoutedEventArgs e)
		{
			const string message = "(c)Airrr(r) '26\n\nTo create your scene use GOXEL software\nset cube size to 150x150x150 starting @ 0,0,0,\nexport as text with name scene.txt";
			const string title = "Snow3D";
			MessageBox.Show(message, title);
		}




		





		
		
		
	



	
		
		
		
		
		
		
		
		
	
		
		
		
		
		
		
		
	}
}