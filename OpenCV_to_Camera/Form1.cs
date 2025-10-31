using OpenCvSharp;
using OpenCvSharp.Dnn;
using OpenCvSharp.Extensions;
using OpenCvSharp.ML;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace OpenCV_to_Camera
{
    public partial class Form1 : Form
    {
        private VideoCapture MyCapture;//相机设备
        public Form1()
        {
            InitializeComponent();
        }
        private bool IsOpen = false;//相机开关
        private bool SaveImgFlag = false;//图片保存
        private string filePath = "";//文件路径

        private Mat NewImage = Cv2.ImRead("..\\..\\test.png");
        private OpenCvSharp.Point lineP1;
        private bool isLineP1Set = false;
        private List<Mat> tempImage = new List<Mat>();

        public class EnumDevices
        {
            /// <summary>
            /// 枚举视频设备
            /// </summary>
            public static IEnumerable<string> Devices
            {
                get
                {
                    IMoniker[] monikers = new IMoniker[5];//定义一个数组用于存储设备的 IMoniker
                    var devEnum = Activator.CreateInstance(Type.GetTypeFromCLSID(SystemDeviceEnum))
                        as ICreateDevEnum;//创建设备枚举器
                    IEnumMoniker moniker;//定义一个用于存储设备枚举器的接口
                    if (devEnum.CreateClassEnumerator(VideoInputDevice, out moniker, 0) == 0)
                    {
                        while (true)
                        {
                            int hr = moniker.Next(1, monikers, IntPtr.Zero);
                            //从设备枚举器中获取设备的 IMoniker
                            if (hr != 0 || monikers[0] == null)
                                break;
                            yield return GetName(monikers[0]);//返回设备名称
                            foreach (var i in monikers)
                            {
                                if (i != null)
                                    Marshal.ReleaseComObject(i);
                            }
                        }
                        Marshal.ReleaseComObject(moniker);
                    }
                    Marshal.ReleaseComObject(devEnum);
                    //释放资源
                }
            }
            /// <summary>
            /// 获取设备名称
            /// </summary>
            /// <param name="moniker"></param>
            /// <returns></returns>
            static string GetName(IMoniker moniker)
            {
                IPropertyBag property;//定义属性包接口
                object value;//定义用于存储属性值的变量
                object temp = null;
                try
                {
                    Guid guid = typeof(IPropertyBag).GUID;//获取属性包的 GUID
                    moniker.BindToStorage(null, null, ref guid, out temp);//绑定到存储
                    property = temp as IPropertyBag;//将临时变量转换为属性包接口
                    int hr = property.Read("FriendlyName", out value, null);//读取 FriendlyName 属性
                    Marshal.ThrowExceptionForHR(hr);//将 HRESULT 错误代码转换为异常
                    return value as string;//返回 FriendlyName 属性值
                }
                catch (Exception)
                {
                    return null;
                }
                finally
                {
                    if (temp != null)
                    {
                        Marshal.ReleaseComObject(temp);
                    }
                }
            }
            static readonly Guid SystemDeviceEnum =
                new Guid(0x62BE5D10, 0x60EB, 0x11D0, 0xBD, 0x3B, 0x00, 0xA0, 0xC9, 0x11, 0xCE, 0x86);
            //定义用于设备枚举的 GUID
            static readonly Guid VideoInputDevice =
                new Guid(0x860BB310, 0x5D01, 0x11D0, 0xBD, 0x3B, 0x00, 0xA0, 0xC9, 0x11, 0xCE, 0x86);
            //定义用于视频输入设备的 GUID
            [Flags]
            enum CDef
            {
                None = 0x0,
                ClassDefault = 0x1,
                BypassClassManager = 0x2,
                ClassLegacy = 0x4,
                MeritAboveDoNotUse = 0x8,
                DevmonCMGRDevice = 0x10,
                DevmonDMO = 0x20,
                DevmonPNPDevice = 0x40,
                DevmonFilter = 0x80,
                DevmonSelectiveMask = 0xF0
            }
            //定义枚举标志
            [ComImport]
            [SuppressUnmanagedCodeSecurity]
            [Guid("3127CA40-446E-11CE-8135-00AA004BB851")]
            [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IErrorLog
            {
                [PreserveSig]
                int AddError([In][MarshalAs(UnmanagedType.LPWStr)] string pszPropName,
                    [In] System.Runtime.InteropServices.ComTypes.EXCEPINFO pExcepInfo);
            }
            //定义 COM 接口 IErrorLog
            [ComImport]
            [Localizable(false)]
            [SuppressUnmanagedCodeSecurity]
            [Guid("55272A00-42CB-11CE-8135-00AA004BB851")]
            [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IPropertyBag
            {
                [PreserveSig]
                int Read([In][MarshalAs(UnmanagedType.LPWStr)] string pszPropName, [MarshalAs(UnmanagedType.Struct)] out object pVar, [In] IErrorLog pErrorLog);

                [PreserveSig]
                int Write([In][MarshalAs(UnmanagedType.LPWStr)] string pszPropName, [In][MarshalAs(UnmanagedType.Struct)] ref object pVar);
            }
            //定义 COM 接口 IPropertyBag
            [ComImport]
            [SuppressUnmanagedCodeSecurity]
            [Guid("29840822-5B84-11D0-BD3B-00A0C911CE86")]
            [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface ICreateDevEnum
            {
                [PreserveSig]
                int CreateClassEnumerator([In][MarshalAs(UnmanagedType.LPStruct)] Guid pType, out IEnumMoniker ppEnumMoniker, [In] CDef dwFlags);
            }
            //定义 COM 接口 ICreateDevEnum
        }
        //枚举视频设备类,也可以调用AF解决

        private void button1_Click(object sender, EventArgs e)//查找相机列表并打印
        {
            comboBox1.Items.Clear();//清除列表
            foreach (var item in EnumDevices.Devices)
            {
                comboBox1.Items.Add(item);//打印设备名称
            }
            if (comboBox1.Items.Count == 0)
            {
                MessageBox.Show("没有摄像头，请检查设备连接");
            }
            else
            {
                comboBox1.SelectedIndex = 0;//默认移动第一个
            }
            //读取相机列表
        }

        private void button2_Click(object sender, EventArgs e)//打开相机
        {
            Mat Image = new Mat();//声明实例Mat类
            int selectedCameraIndex = comboBox1.SelectedIndex; // 获取选择的相机索引
            if (selectedCameraIndex >= 0 && selectedCameraIndex < EnumDevices.Devices.Count())
            {
                MyCapture = new VideoCapture(selectedCameraIndex); // 使用选择的相机索引
                //MyCapture.Get(0);
                while (true)//读取视频每帧的循环
                {
                    MyCapture.Read(Image);
                    if (!MyCapture.IsOpened())
                    {
                        MessageBox.Show("摄像头打开失败");
                        IsOpen = false;
                        break;
                    }//判断是否还有视频图像
                    IsOpen = true;//更新相机开关状态
                    double pbWidth = pictureBox1.Width;
                    double pbHeight = pictureBox1.Height;
                    double scale = Math.Min(pbWidth / Image.Width, pbHeight / Image.Height);
                    Mat resized = new Mat();
                    Cv2.Resize(Image, resized, new OpenCvSharp.Size(Image.Width * scale, Image.Height * scale));
                    pictureBox1.Image = OpenCvSharp.Extensions.BitmapConverter.ToBitmap(resized);
                    //在pictureBox1中播放视频，需要先转bitmap
                    Cv2.WaitKey();
                }
            }
            else
            {
                MessageBox.Show("请选择有效的相机！");
            }
            FileStorage fs = new FileStorage("camAndGripperPoints.xml", FileStorage.Modes.Read);

        }

        private void button3_Click(object sender, EventArgs e)//保存图片
        {
            SaveFileDialog saveImageDialog = new SaveFileDialog();
            saveImageDialog.Title = "图片保存";
            saveImageDialog.Filter = "jpg图片|*.jpg|gif图片|*.gif|png图片|*.png|" +
                "jpeg图片|*.jpeg|BMP图片|*.bmp";
            //文件类型过滤，只可选择图片的类型
            saveImageDialog.FilterIndex = 1;//设置默认文件类型显示顺序 
            saveImageDialog.FileName = "图片保存"; //设置默认文件名，可为空
            saveImageDialog.RestoreDirectory = true;
            //OpenFileDialog与SaveFileDialog都有RestoreDirectory属性，这个属性默认是false，
            //打开一个文件后，那么系统默认目录就会指向刚才打开的文件。如果设为true就会使用系统默认目录
            if (saveImageDialog.ShowDialog() == DialogResult.OK)
            {
                string fileName = saveImageDialog.FileName.ToString();
                if (fileName != "" && fileName != null)
                {
                    string fileExtName = fileName.Substring(fileName.LastIndexOf(".") + 1).ToString();
                    System.Drawing.Imaging.ImageFormat imgformat = null;
                    if (fileExtName != "")
                    {
                        switch (fileExtName)
                        {
                            case "jpg":
                                imgformat = System.Drawing.Imaging.ImageFormat.Jpeg;
                                break;
                            case "png":
                                imgformat = System.Drawing.Imaging.ImageFormat.Png;
                                break;
                            case "gif":
                                imgformat = System.Drawing.Imaging.ImageFormat.Gif;
                                break;
                            case "bmp":
                                imgformat = System.Drawing.Imaging.ImageFormat.Bmp;
                                break;
                            default:
                                imgformat = System.Drawing.Imaging.ImageFormat.Jpeg;
                                break;
                        }
                        try
                        {
                            MessageBox.Show("保存路径：" + fileName, "提示",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                            pictureBox1.Image.Save(fileName, imgformat);
                        }
                        catch
                        {
                            MessageBox.Show("图片保存失败！");
                        }//保护性语句
                    }
                }
            }
        }

        private void Form1_Load(object sender, EventArgs e)//Load只在初始化时加载一次
        {
            Mat NewImage = Cv2.ImRead("..\\..\\test.png");//注意相对路径
            //Mat NewImage = Cv2.ImRead(@"..\test.png");//相对路径另一种写法
            Mat src = new Mat("..\\..\\test.png", ImreadModes.Grayscale);//灰度图
            Mat src_color = new Mat("..\\..\\test.png", ImreadModes.ReducedColor8);//8位彩图
            //Cv2.CopyMakeBorder(src, NewImage, 10, 10, 10, 10, BorderTypes.Constant, Scalar.Black);
            ////添加边框
            //Cv2.FindContours(src, NewImage,);
            //Cv2.DrawContours();
            ////绘制轮廓
            Cv2.ImShow("NewImage", NewImage);
            Cv2.ResizeWindow("NewImage", 1920, 1080);
            //调整窗口大小，显示局部，不改变源图像比例尺寸
            Cv2.SetMouseCallback("NewImage", MyMouseBack);
            Cv2.WaitKey();
            Cv2.DestroyWindow("NewImage");
            Mat dst = new Mat();
            Cv2.Canny(NewImage, dst, 50, 200);
            //彩色图像边缘检测算法，低阈值50，高阈值200
            Mat blur = new Mat();
            Cv2.GaussianBlur(src, blur, new OpenCvSharp.Size(5, 5), 1.5);
            //灰度图高斯模糊
            Mat median = new Mat();
            Cv2.MedianBlur(src, median, 15);
            //灰度图中值滤波  
            Mat gradX = new Mat();
            Mat gradY = new Mat();
            Mat edges = new Mat();
            Cv2.Sobel(dst, gradX, MatType.CV_16S, 1, 0, 3, scale: 1, delta: 0, BorderTypes.Default);
            Cv2.Sobel(dst, gradY, MatType.CV_16S, 0, 1, 3, scale: 1, delta: 0, BorderTypes.Default);
            Cv2.ConvertScaleAbs(gradX, gradX);
            Cv2.ConvertScaleAbs(gradY, gradY);
            //灰度图转化
            Cv2.AddWeighted(gradX, 0.5, gradY, 0.5, 0, edges);
            //图像合并
            //Sobel边缘检测，不能直接使用CV_8U类型，会导致提取为负数

            using (new Window("src image", NewImage))
            using (new Window("dst image", dst))
            {
                Cv2.WaitKey();
            }
            //打开固定图像，两个窗口分别展示
            Mat TempImage = new Mat(1080, 1920, MatType.CV_8UC1, Scalar.Black);
            //创建展示画布
            Rect srcROI = new Rect(0, 0, 960, 540);   //左上四分之一区域
            Rect dstROI = new Rect(960, 0, 960, 540); //右上四分之一区域
            Rect blurROI = new Rect(0, 540, 960, 540);//左下四分之一区域
            Rect edgeROI = new Rect(960, 540, 960, 540);//右下四分之一区域
            Rect MedianROI = new Rect(480, 270, 960, 540);//中间
            //分屏检测展示
            Mat srcResized = new Mat();
            Mat dstResized = new Mat();
            Mat blurResized = new Mat();
            Mat edgeResized = new Mat();
            Mat medianResized = new Mat();
            Cv2.Resize(src, srcResized, new OpenCvSharp.Size(srcROI.Width, srcROI.Height), interpolation: InterpolationFlags.Area);
            Cv2.Resize(dst, dstResized, new OpenCvSharp.Size(dstROI.Width, dstROI.Height), interpolation: InterpolationFlags.Area);
            Cv2.Resize(blur, blurResized, new OpenCvSharp.Size(blurROI.Width, blurROI.Height), interpolation: InterpolationFlags.Area);
            Cv2.Resize(edges, edgeResized, new OpenCvSharp.Size(edgeROI.Width, edgeROI.Height), interpolation: InterpolationFlags.Area);
            Cv2.Resize(median, medianResized, new OpenCvSharp.Size(MedianROI.Width, MedianROI.Height), interpolation: InterpolationFlags.Area);
            srcResized.CopyTo(TempImage[srcROI]);
            dstResized.CopyTo(TempImage[dstROI]);
            blurResized.CopyTo(TempImage[blurROI]);
            edgeResized.CopyTo(TempImage[edgeROI]);
            medianResized.CopyTo(TempImage[MedianROI]);
            Cv2.ImShow("TempImage", TempImage);
            Cv2.WaitKey();
            Cv2.DestroyWindow("TempImage");

            //Mat markers32s = new Mat();
            //Cv2.CvtColor(src_color, markers32s, ColorConversionCodes.BGR2GRAY);
            //markers32s.ConvertTo(markers32s, MatType.CV_32SC1);
            //Cv2.Watershed(src_color, markers32s);
            ////分水岭算法,未前处理会导致分割不良，从而无法分割，需要先进行预处理
            //Mat markers8u = new Mat(1080, 1920, MatType.CV_8UC3, Scalar.Black);
            //Cv2.ImShow("WaterImage", markers8u);
            //Cv2.ResizeWindow("WaterImage", 1920, 1080);
            //Cv2.WaitKey();
            //Cv2.DestroyWindow("WaterImage");
        }

        void MyMouseBack(MouseEventTypes @event, int x, int y, MouseEventFlags flags, IntPtr userData)
        {
            //处理左键按下事件：记录起始点
            if (@event == MouseEventTypes.LButtonDown)
            {
                lineP1 = new OpenCvSharp.Point(x, y);
                isLineP1Set = true;
            }
            //处理鼠标移动事件：实时预览线段
            else if (@event == MouseEventTypes.MouseMove && (flags & MouseEventFlags.LButton) == MouseEventFlags.LButton)
            {
                if (isLineP1Set)
                {
                    //创建临时图像防止线条残留和连续
                    using (Mat temp = NewImage.Clone())
                    {
                        OpenCvSharp.Point lineP2 = new OpenCvSharp.Point(x, y);
                        Cv2.Line(temp, lineP1, lineP2, Scalar.Black, 5);
                        Cv2.ImShow("NewImage", temp);
                    }
                }
            }
            //处理左键松开事件：完成最终绘制
            else if (@event == MouseEventTypes.LButtonUp)
            {
                if (isLineP1Set)
                {
                    OpenCvSharp.Point lineP2 = new OpenCvSharp.Point(x, y);
                    Cv2.Line(NewImage, lineP1, lineP2, Scalar.Black, 5);
                    isLineP1Set = false;
                    Cv2.ImShow("NewImage", NewImage);
                }
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            MyCapture.Release();
            //// 读取 BGR 图像
            //Mat image = Cv2.ImRead("./1.png", ImreadModes.Color);
            //// 转换为灰度图
            //Mat grayImage = new Mat();
            //Cv2.CvtColor(image, grayImage, ColorConversionCodes.BGR2GRAY);
            //// 分解 BGR 通道
            //Mat[] channels;
            //Cv2.Split(image, out channels); // 自动创建 channels 数组
            //Mat B_img = channels[0];  // 蓝色通道
            //Mat G_img = channels[1];  // 绿色通道
            //Mat R_img = channels[2];  // 红色通道
            //                          // 转换为 HSV 空间
            //Mat HSVImage = new Mat();
            //Cv2.CvtColor(image, HSVImage, ColorConversionCodes.BGR2HSV);
            //// 分解 HSV 通道
            //Mat[] HSVchannels;
            //Cv2.Split(HSVImage, out HSVchannels);
            //Mat H_img = HSVchannels[0];  // 色相通道
            //Mat S_img = HSVchannels[1];  // 饱和度通道
            //Mat V_img = HSVchannels[2];  // 明度通道
        }

        private void button5_Click(object sender, EventArgs e)
        {
            Mat image2 = Mat.Zeros(120, 120, MatType.CV_8UC3);//生成全零矩阵
            Rect rec1 = new Rect(10, 30, 60, 20);
            Rect rec2 = new Rect(30, 10, 20, 60);//定义矩阵对象
            Cv2.Rectangle(image2, rec1, Scalar.White, -1);//画横矩形
            Cv2.Rectangle(image2, rec2, Scalar.White, -1);//画竖矩形
            OpenCvSharp.Point pt1 = new OpenCvSharp.Point(10, 30);
            OpenCvSharp.Point pt2 = new OpenCvSharp.Point(70, 50);
            Cv2.Rectangle(image2, pt1, pt2, Scalar.Yellow, 2);//黄色矩形镶边
            OpenCvSharp.Point pt3 = new OpenCvSharp.Point(30, 10);
            OpenCvSharp.Point pt4 = new OpenCvSharp.Point(50, 70);
            Cv2.Rectangle(image2, pt3, pt4, Scalar.Yellow, 2);//黄色矩形镶边2
            OpenCvSharp.Point pt5 = new OpenCvSharp.Point(30, 30);
            OpenCvSharp.Point pt6 = new OpenCvSharp.Point(50, 50);
            Cv2.Rectangle(image2, pt5, pt6, Scalar.Red, 3);//红色矩形覆盖（中央）
            Cv2.ImShow("红十字", image2);//显示图像
            Cv2.WaitKey();
            //绘制红十字
            Mat image3 = Mat.Zeros(600, 600, MatType.CV_8UC3);//生成全零矩阵
            Cv2.Ellipse(image3, new OpenCvSharp.Point(60, 60),
                new OpenCvSharp.Size(30, 7.5), 90, 0, 360, Scalar.Green, 2, LineTypes.AntiAlias);
            Cv2.Ellipse(image3, new OpenCvSharp.Point(60, 60),
                new OpenCvSharp.Size(30, 7.5), 0, 0, 360, Scalar.Green, 2, LineTypes.AntiAlias);
            Cv2.Ellipse(image3, new OpenCvSharp.Point(60, 60),
                new OpenCvSharp.Size(30, 7.5), 45, 0, 360, Scalar.Green, 2, LineTypes.AntiAlias);
            Cv2.Ellipse(image3, new OpenCvSharp.Point(60, 60),
                new OpenCvSharp.Size(30, 7.5), -45, 0, 360, Scalar.Green, 2, LineTypes.AntiAlias);
            Cv2.Circle(image3, new OpenCvSharp.Point(60, 60), 5,
                Scalar.Green, 2, LineTypes.AntiAlias);
            //绘制圆形与椭圆线
            //RNG rNG = new RNG();//OpenCV随机数
            Cv2.PutText(image3, "Hallo World!", new OpenCvSharp.Point(100, 100),
               0, 1, Scalar.White, 2, LineTypes.Link8);
            int baseline = 0;
            Cv2.GetTextSize("Hallo World!", 0, 1, 1, out baseline);
            Cv2.ConvertScaleAbs(image3, image3, 2, 100);//图像线性变换，增强对比度，放大2倍并加100亮度
            Cv2.ImShow("联合", image3);//显示图像
            Cv2.WaitKey();
        }

        private void btnHist_Click(object sender, EventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "选择图片";
            dlg.Filter = "图像文件|*.jpg;*.jpeg;*.png;*.bmp|所有文件|*.*";
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                // 读取图像并显示
                Mat HistTemp = Cv2.ImRead(dlg.FileName, ImreadModes.Color);
                if (HistTemp.Empty())
                {
                    MessageBox.Show("无法读取图像", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                // 显示原图
                Mat dstImg = new Mat();
                Cv2.Resize(HistTemp, dstImg, new OpenCvSharp.Size(1280, 720), 0, 0, InterpolationFlags.Linear);//图像压缩显示
                Cv2.ImShow("HistTemp", dstImg);
                // 转灰度
                Mat gray = new Mat();
                Cv2.CvtColor(HistTemp, gray, ColorConversionCodes.BGR2GRAY);
                // 计算直方图
                Mat hist = new Mat();
                int bins = 256;
                int[] histSize = { bins };
                float[] histRange = { 0, 256 };
                int[] channels = { 0 };
                Rangef[] ranges = { new Rangef(0, 256) };
                Cv2.CalcHist(
                    images: new[] { gray },
                    channels: new[] { 0 },
                    mask: null,
                    hist: hist,
                    dims: 1,
                    histSize: histSize,
                    ranges: ranges
                );
                // 绘制直方图曲线
                double maxVal = 0, minVal = 0;
                Cv2.MinMaxLoc(hist, out minVal, out maxVal);
                int scale = 2;
                int histHeight = 256;
                Mat histImg = Mat.Zeros(histHeight, bins * scale, MatType.CV_8UC3);
                for (int i = 0; i < bins; i++)
                {
                    float bin_val = hist.At<float>(i);
                    int intensity = (int)(bin_val * histHeight / maxVal);//要绘制的高度
                    Cv2.Rectangle(histImg, new OpenCvSharp.Point(i * scale, histHeight - 1),
                        new OpenCvSharp.Point((i + 1) * scale - 1, histHeight - intensity), Scalar.White);
                }
                // 显示直方图
                Cv2.ImShow("Histogram", histImg);
                var parameters = new int[] { (int)ImwriteFlags.JpegQuality, 90 };//键值对参数必须为双数
                Cv2.ImWrite("Histogram2.jpg", gray, parameters);//param参数，保存图像
                Cv2.WaitKey();
            }
        }

        private void button6_Click(object sender, EventArgs e)
        {
            Mat src = Cv2.ImRead("Histogram2.jpg", ImreadModes.Grayscale);
            //Cv2.EqualizeHist(src, src);//直方图均衡化
            Cv2.Resize(src, src, new OpenCvSharp.Size(1280, 720), 0, 0, InterpolationFlags.Linear);
            Cv2.Threshold(src, src, 127, 255, ThresholdTypes.Binary);//固定阈值
            Cv2.AdaptiveThreshold(src, src, 255, AdaptiveThresholdTypes.MeanC, ThresholdTypes.Binary, 11, 2);//自适应阈值
            Cv2.ImShow("EqualizeHist", src);
            Cv2.WaitKey();

            //Rect temp = new OpenCvSharp.Rect(0, 0, 1, 1);
            //Cv2.FloodFill(src, new OpenCvSharp.Point(0, 0), Scalar.White,out temp, 
            //    Scalar.Black,Scalar.White, FloodFillFlags.FixedRange);//FloodFill漫水填充分割
            //Cv2.PyrDown(src, src);//图像金字塔下采样
            //Cv2.PyrUp(src, src);//图像金字塔上采样
            //Cv2.Laplacian(src, src, MatType.CV_8U, 3, scale: 1, delta: 0, BorderTypes.Default);//拉普拉斯算子
            //Cv2.Dilate(src, src, MatType.CV_8U, new OpenCvSharp.Point(-1, -1), 1, BorderTypes.Default);//膨胀
            //Cv2.Erode(src, src, MatType.CV_8U, new OpenCvSharp.Point(-1, -1), 1, BorderTypes.Default);//腐蚀
            //Cv2.MorphologyEx(src, src, MorphTypes.Close, MatType.CV_8U, new OpenCvSharp.Point(-1, -1), 1, BorderTypes.Default);//闭运算
            //Cv2.MorphologyEx(src, src, MorphTypes.Open, MatType.CV_8U, new OpenCvSharp.Point(-1, -1), 1, BorderTypes.Default);//开运算
            //Cv2.MorphologyEx(src, src, MorphTypes.Gradient, MatType.CV_8U, new OpenCvSharp.Point(-1, -1), 1, BorderTypes.Default);//梯度运算
            //Cv2.MorphologyEx(src, src, MorphTypes.TopHat, MatType.CV_8U, new OpenCvSharp.Point(-1, -1), 1, BorderTypes.Default);//顶帽运算
            //Cv2.MorphologyEx(src, src, MorphTypes.BlackHat, MatType.CV_8U, new OpenCvSharp.Point(-1, -1), 1, BorderTypes.Default);//底帽运算
        }

        private void button7_Click(object sender, EventArgs e)
        {
            // SVM向量机示例
            // 设置训练数据
            int[] labels = { 1, -1, -1, -1 };
            float[,] trainingData = { { 501, 10 }, { 255, 10 }, { 501, 255 }, { 10, 501 } };
            Mat trainingDataMat = new Mat(4, 2, MatType.CV_32F, trainingData);
            Mat labelsMat = new Mat(4, 1, MatType.CV_32SC1, labels);
            // 创建并配置SVM分类器
            SVM svm = SVM.Create();
            svm.Type = SVM.Types.CSvc;
            svm.KernelType = SVM.KernelTypes.Linear;
            svm.TermCriteria = new TermCriteria(CriteriaTypes.MaxIter, 100, 1e-6);
            //使用训练数据和标签进行分类
            svm.Train(trainingDataMat, SampleTypes.RowSample, labelsMat);
            // 创建可视化图像
            int width = 512, height = 512;
            Mat image = Mat.Zeros(height, width, MatType.CV_8UC3);
            // 根据 SVM 的决策区域设置颜色
            Vec3b green = new Vec3b(0, 255, 0), blue = new Vec3b(255, 0, 0);
            for (int i = 0; i < image.Rows; i++)
            {
                for (int j = 0; j < image.Cols; j++)
                {
                    //创建一个包含当前坐标的样本
                    Mat sampleMat = new Mat(1, 2, MatType.CV_32F, new float[] { j, i });
                    //使用 SVM 对样本进行预测
                    float response = svm.Predict(sampleMat);
                    //根据预测结果设置图像颜色
                    if (response == 1)
                        image.At<Vec3b>(i, j) = green;
                    else if (response == -1)
                        image.At<Vec3b>(i, j) = blue;
                }
            }
            // 在图像上显示训练数据点
            int thickness = -1;
            Cv2.Circle(image, new OpenCvSharp.Point(501, 10), 5, new Scalar(0, 0, 0), thickness);
            Cv2.Circle(image, new OpenCvSharp.Point(255, 10), 5, new Scalar(255, 255, 255), thickness);
            Cv2.Circle(image, new OpenCvSharp.Point(501, 255), 5, new Scalar(255, 255, 255), thickness);
            Cv2.Circle(image, new OpenCvSharp.Point(10, 501), 5, new Scalar(255, 255, 255), thickness);
            // 在图像上显示支持向量
            thickness = 2;
            Mat sv = svm.GetSupportVectors();
            for (int i = 0; i < sv.Rows; i++)
            {
                Point2f v = sv.At<Point2f>(i);
                Cv2.Circle(image, new OpenCvSharp.Point((int)v.X, (int)v.Y), 6, new Scalar(128, 128, 128), thickness);
            }
            //保存并显示图像
            Cv2.ImWrite("result.png", image);
            Cv2.ImShow("SVM", image);
            Cv2.WaitKey();
            return;
        }

        private void button8_Click(object sender, EventArgs e)
        {
            // K-Means聚类示例
            // 生成随机样本数据
            Mat samples = new Mat(100, 2, MatType.CV_32F);
            Cv2.Randu(samples, new Scalar(0, 0), new Scalar(100, 100));
            // 设置K值和迭代条件
            int K = 3;
            Mat labels = new Mat(); Mat centers = new Mat();
            Cv2.Kmeans(samples, K, labels, new TermCriteria(CriteriaTypes.Eps | CriteriaTypes.MaxIter, 10, 0.1), 1, KMeansFlags.PpCenters, centers);
            // 可视化聚类结果
            Scalar[] colors = new Scalar[]
            {
                new Scalar(255, 0, 0),
                new Scalar(0, 255, 0),
                new Scalar(0, 0, 255)
            };
            Mat resultImage = new Mat(400, 400, MatType.CV_8UC3, new Scalar(255, 255, 255));
            for (int i = 0; i < samples.Rows; i++)
            {
                float x = samples.At<float>(i, 0);
                float y = samples.At<float>(i, 1);
                int label = labels.At<int>(i);
                Cv2.Circle(resultImage, new OpenCvSharp.Point((int)x * 4, (int)y * 4), 3, colors[label], -1);
            }
            // 绘制聚类中心
            for (int i = 0; i < centers.Rows; i++)
            {
                float centerX = centers.At<float>(i, 0);
                float centerY = centers.At<float>(i, 1);
                Cv2.Circle(resultImage, new OpenCvSharp.Point((int)centerX * 4, (int)centerY * 4), 6, colors[i], 2);
                Cv2.PutText(resultImage, $"Center {i + 1}", new OpenCvSharp.Point((int)centerX * 4 + 10, (int)centerY * 4 - 10),
                    HersheyFonts.HersheySimplex, 0.5, colors[i], 1);
            }
            Cv2.ImShow("K-means Clustering Result", resultImage);
            Cv2.WaitKey(0);
            Cv2.DestroyAllWindows();
        }

        private void button9_Click(object sender, EventArgs e)
        {
            // 生成一些随机数据点
            Random rand = new Random();
            List<OpenCvSharp.Point> points = new List<OpenCvSharp.Point>();
            for (int i = 0; i < 100; i++)
            {
                int x = rand.Next(50, 150);
                int y = (int)(0.6 * x + rand.Next(-20, 20));
                points.Add(new OpenCvSharp.Point(x, y));
            }
            // 将点转换为Mat
            Mat data = new Mat(points.Count, 2, MatType.CV_32FC1);
            for (int i = 0; i < points.Count; i++)
            {
                data.Set<float>(i, 0, points[i].X);
                data.Set<float>(i, 1, points[i].Y);
            }
            // 执行PCA
            PCA pca = new PCA(data, new Mat(), PCA.Flags.DataAsRow);
            // 获取主成分
            Mat eigenvectors = pca.Eigenvectors;
            Mat eigenvalues = pca.Eigenvalues;
            Mat mean = pca.Mean;
            // 计算主成分方向
            Point2f meanPoint = new Point2f(mean.At<float>(0), mean.At<float>(1));
            Point2f pc1 = new Point2f(
                eigenvectors.At<float>(0, 0) * (float)Math.Sqrt(eigenvalues.At<float>(0)),
                eigenvectors.At<float>(0, 1) * (float)Math.Sqrt(eigenvalues.At<float>(0))
            );
            Point2f pc2 = new Point2f(
                eigenvectors.At<float>(1, 0) * (float)Math.Sqrt(eigenvalues.At<float>(1)),
                eigenvectors.At<float>(1, 1) * (float)Math.Sqrt(eigenvalues.At<float>(1))
            );
            // 创建可视化图像
            Mat resultImage = new Mat(300, 300, MatType.CV_8UC3, new Scalar(255, 255, 255));
            // 绘制数据点
            foreach (OpenCvSharp.Point point in points)
            {
                Cv2.Circle(resultImage, point, 2, new Scalar(0, 0, 255), -1);
            }
            // 绘制主成分轴
            Cv2.ArrowedLine(resultImage,
                new OpenCvSharp.Point((int)meanPoint.X, (int)meanPoint.Y),
                new OpenCvSharp.Point((int)(meanPoint.X + pc1.X * 3), (int)(meanPoint.Y + pc1.Y * 3)),
                new Scalar(0, 255, 0), 2);
            Cv2.ArrowedLine(resultImage,
                new OpenCvSharp.Point((int)meanPoint.X, (int)meanPoint.Y),
                new OpenCvSharp.Point((int)(meanPoint.X + pc2.X * 3), (int)(meanPoint.Y + pc2.Y * 3)),
                new Scalar(255, 0, 0), 2);
            // 添加标签
            Cv2.PutText(resultImage, "PC1",
                new OpenCvSharp.Point((int)(meanPoint.X + pc1.X * 3) + 5, (int)(meanPoint.Y + pc1.Y * 3)),
                HersheyFonts.HersheySimplex, 0.5, new Scalar(0, 255, 0), 1);
            Cv2.PutText(resultImage, "PC2",
                new OpenCvSharp.Point((int)(meanPoint.X + pc2.X * 3) + 5, (int)(meanPoint.Y + pc2.Y * 3)),
                HersheyFonts.HersheySimplex, 0.5, new Scalar(255, 0, 0), 1);
            // 显示结果
            Cv2.ImShow("PCA Visualization", resultImage);
            Cv2.WaitKey(0);
            Cv2.DestroyAllWindows();
        }

        private void button10_Click(object sender, EventArgs e)
        {
            Mat image = Mat.Zeros(512, 512, MatType.CV_8UC3);
            // 设置训练数据
            int[] labels = { 1, -1, 1, 1, -1, 1, -1, 1, -1, -1 };
            Mat labelsMat = new Mat(10, 1, MatType.CV_32SC1, labels);
            float[,] trainingData = {
                {501,150}, {255,10}, {501,255}, {10,501}, {25,80},
                {150,300}, {77,200}, {300,300}, {45,250}, {200,200} };
            Mat trainingDataMat = new Mat(10, 2, MatType.CV_32F, trainingData);
            //创建贝叶斯分类器并训练分类器
            NormalBayesClassifier model = NormalBayesClassifier.Create();
            model.Train(trainingDataMat, SampleTypes.RowSample, labelsMat);
            Vec3b green = new Vec3b(0, 255, 0), blue = new Vec3b(255, 0, 0);
            for (int i = 0; i < image.Rows; i++)
            {
                for (int j = 0; j < image.Cols; ++j)
                {
                    //创建一个包含当前坐标的样本
                    Mat sampleMat = new Mat(1, 2, MatType.CV_32F, new float[] { j, i });
                    //使用贝叶斯分类器对样本进行预测
                    float response = model.Predict(sampleMat);
                    //根据预测结果设置图像颜色
                    if (response == 1)
                        image.At<Vec3b>(i, j) = green;
                    else if (response == -1)
                        image.At<Vec3b>(i, j) = blue;
                }
            }
            //显示训练数据
            int thickness = -1;
            Scalar c1 = Scalar.All(0); //标记为 1 的显示为黑点
            Scalar c2 = Scalar.All(255); //标记为 -1 的显示为白点
            //绘图时，先宽后高，对应先列后行
            for (int i = 0; i < labelsMat.Rows; i++)
            {
                float v = trainingDataMat.At<float>(i);
                OpenCvSharp.Point pt = new OpenCvSharp.Point(
                    (int)trainingDataMat.At<float>(i, 0),
                    (int)trainingDataMat.At<float>(i, 1));
                if (labels[i] == 1)
                    Cv2.Circle(image, pt, 5, c1, thickness);
                else if (labels[i] == -1)
                    Cv2.Circle(image, pt, 5, c2, thickness);
            }
            Cv2.ImShow("Bayes Classifier", image);
            Cv2.WaitKey();
        }

        private void button11_Click(object sender, EventArgs e)
        {
            // 加载预训练的Caffe模型
            Net net = CvDnn.ReadNetFromCaffe("deploy.prototxt", "model.caffemodel");
            // 加载Tensorflow预训练模型
            //CvDnn.ReadNetFromTensorflow("frozen_inference_graph.pb", "ssd_mobilenet_v2_coco_2018_03_29.pbtxt");
            Mat image = Cv2.ImRead("image.jpg");
            if (image.Empty())
            {
                MessageBox.Show("Failed to load image!");
                return;
            }
            Mat blob = CvDnn.BlobFromImage(image, 1.0, new OpenCvSharp.Size(224, 224), new Scalar(104, 117, 123));
            net.SetInput(blob);
            Mat prob = net.Forward();
            double minVal, maxVal;
            OpenCvSharp.Point minLoc, maxLoc;
            prob.Reshape(1, 1).MinMaxLoc(out minVal, out maxVal, out minLoc, out maxLoc);
            int classId = maxLoc.X;
            double confidence = maxVal;
            MessageBox.Show($"Class ID: {classId}, Confidence: {confidence:F4}");

            //// YOLOv3模型加载示例
            //try
            //{
            //    // 加载YOLO模型
            //    Net netYOLO = CvDnn.ReadNetFromDarknet("yolov3.cfg", "yolov3.weights");
            //    // 加载图像
            //    Mat imageYOLO = Cv2.ImRead("image.jpg");
            //    if (imageYOLO.Empty())
            //    {
            //        MessageBox.Show("Failed to load image!");
            //        return;
            //    }
            //    // 预处理图像
            //    Mat blobYOLO = CvDnn.BlobFromImage(imageYOLO, 1.0 / 255.0, new OpenCvSharp.Size(416, 416), new Scalar(0, 0, 0), true, false);
            //    // 设置输入
            //    net.SetInput(blobYOLO);
            //    // 前向传播
            //    string[] outputLayerNames = net.GetUnconnectedOutLayersNames();
            //    Mat[] outs = outputLayerNames.Select(_ => new Mat()).ToArray();
            //    net.Forward(outs, outputLayerNames);
            //    // 解析检测结果
            //    for (int i = 0; i < outs.Length; i++)
            //    {
            //        float[] data = new float[outs[i].Cols];
            //        for (int j = 0; j < outs[i].Rows; j++)
            //        {
            //            // 获取一行数据
            //            unsafe
            //            {
            //                float* ptr = (float*)outs[i].Ptr(j);
            //                for (int k = 0; k < outs[i].Cols; k++)
            //                {
            //                    data[k] = ptr[k];
            //                }
            //            }
            //            // 获取类别分数
            //            Mat scores = new Mat(1, outs[i].Cols - 5, MatType.CV_32FC1);
            //            for (int k = 5; k < outs[i].Cols; k++)
            //            {
            //                scores.Set(0, k - 5, data[k]);
            //            }
            //            // 找到最大置信度的类别
            //            Cv2.MinMaxLoc(scores, out _, out double maxScore, out _, out OpenCvSharp.Point maxClassPoint);
            //            if (maxScore > 0.5)
            //            {
            //                // 解析边界框坐标
            //                int centerX = (int)(data[0] * image.Width);
            //                int centerY = (int)(data[1] * image.Height);
            //                int width = (int)(data[2] * image.Width);
            //                int height = (int)(data[3] * image.Height);
            //                int left = centerX - width / 2;
            //                int top = centerY - height / 2;

            //                // 绘制边界框
            //                Cv2.Rectangle(imageYOLO, new Rect(left, top, width, height), new Scalar(0, 255, 0), 2);

            //                // 添加类别和置信度标签
            //                string label = $"Class: {maxClassPoint.X}, Conf: {maxScore:F2}";
            //                Cv2.PutText(imageYOLO, label, new OpenCvSharp.Point(left, top - 10),
            //                           HersheyFonts.HersheySimplex, 0.5, new Scalar(0, 255, 0), 1);
            //            }
            //        }
            //    }
            //    // 显示结果
            //    // 将Mat转换为Bitmap以便在PictureBox中显示
            //    Bitmap bitmap = OpenCvSharp.Extensions.BitmapConverter.ToBitmap(image);
            //    pictureBox1.Image = bitmap;
            //    // 或者使用OpenCV窗口显示（可选）
            //    // Cv2.ImShow("Detection", image);
            //    // Cv2.WaitKey(0);
            //}
            //catch (Exception ex)
            //{
            //    MessageBox.Show($"Error: {ex.Message}");
            //}
        }

        private void button12_Click(object sender, EventArgs e)
        {
            // 检查相机是否已打开
            if (!IsOpen || MyCapture == null || !MyCapture.IsOpened())
            {
                MessageBox.Show("请先打开相机！");
                return;
            }
            // 检查pictureBox1是否有图像
            if (pictureBox1.Image == null)
            {
                MessageBox.Show("没有可用的图像！");
                return;
            }
            try
            {
                // 将pictureBox1中的图像转换回Mat格式
                Bitmap bitmap = new Bitmap(pictureBox1.Image);
                Mat frame = OpenCvSharp.Extensions.BitmapConverter.ToMat(bitmap);
                // 加载人眼、人脸模型数据
                OpenCvSharp.CascadeClassifier faceFinder = new CascadeClassifier(@"D:\OpenCV\opencv\sources\data\haarcascades\haarcascade_frontalface_default.xml");
                OpenCvSharp.CascadeClassifier eyeFinder = new CascadeClassifier(@"D:\OpenCV\opencv\sources\data\haarcascades\haarcascade_eye_tree_eyeglasses.xml");
                // 进行检测识别
                Rect[] faceRects = faceFinder.DetectMultiScale(frame);
                Rect[] eyeRects = eyeFinder.DetectMultiScale(frame);
                // 如果有检测到，就绘制结果到图像上
                if (faceRects.Length > 0)
                {
                    Cv2.Rectangle(frame, faceRects[0], new Scalar(0, 0, 255), 3);
                }
                if (eyeRects.Length > 1)
                {
                    Cv2.Rectangle(frame, eyeRects[0], new Scalar(255, 0, 0), 3);
                    Cv2.Rectangle(frame, eyeRects[1], new Scalar(255, 0, 0), 3);
                }
                double pbWidth = pictureBox1.Width;
                double pbHeight = pictureBox1.Height;
                double scale = Math.Min(pbWidth / frame.Width, pbHeight / frame.Height);
                Mat resized = new Mat();
                Cv2.Resize(frame, resized, new OpenCvSharp.Size(frame.Width * scale, frame.Height * scale));
                pictureBox1.Image = OpenCvSharp.Extensions.BitmapConverter.ToBitmap(resized);
                // 或者在新窗口中显示结果（可选）
                // Cv2.ImShow("人脸识别结果", frame);
                // Cv2.WaitKey(1);

                MessageBox.Show($"检测到 {faceRects.Length} 个人脸和 {eyeRects.Length} 只眼睛");
            }
            catch (Exception ex)
            {
                MessageBox.Show("人脸识别过程中出现错误: " + ex.Message);
            }
        }

        private void button13_Click(object sender, EventArgs e)
        {
            VideoCapture capture = new VideoCapture(0);
            Mat frame = new Mat();
            while (true)
            {
                capture.Read(frame);
                if (frame.Empty()) break;
                // 转换到 HSV 色彩空间
                Mat hsv = new Mat();
                Cv2.CvtColor(frame, hsv, ColorConversionCodes.BGR2HSV);
                // 设置颜色范围
                Scalar lowerBound = new Scalar(110, 50, 50); // 蓝色下界
                Scalar upperBound = new Scalar(130, 255, 255); // 蓝色上界
                // 创建掩码
                Mat mask = new Mat();
                Cv2.InRange(hsv, lowerBound, upperBound, mask);
                // 寻找轮廓
                Cv2.FindContours(mask, out OpenCvSharp.Point[][] contours, out HierarchyIndex[] hierarchy, RetrievalModes.List, ContourApproximationModes.ApproxSimple);
                foreach (var contour in contours)
                {
                    if (Cv2.ContourArea(contour) > 1000) // 设置轮廓面积阈值
                    {
                        Cv2.DrawContours(frame, contours, -1, new Scalar(0, 255, 0), 2);
                    }
                }
                Cv2.ImShow("物体追踪", frame);
                if (Cv2.WaitKey(1) == 27) break; // 按下 ESC 键退出
            }
            capture.Release();
            Cv2.DestroyAllWindows();
        }
    }
}

