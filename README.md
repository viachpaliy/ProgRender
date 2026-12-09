# ProgRender.Avalonia3D

Бібліотека контролів для **Avalonia 11**, що виконує **програмний (CPU) рендеринг 3D-мешів**.
Об'єктна модель повторює описану в WPF (Viewport3D → ModelVisual3D → GeometryModel3D →
MeshGeometry3D + Material; світло; камери). Вивід растеризується власним рушієм без GPU/OpenGL,
тому працює всюди, де працює Avalonia.

## Цільові платформи

| TFM | Де працює |
|---|---|
| `netstandard2.0` | .NET Framework 4.6.2+ (Windows), Mono |
| `net8.0` | .NET 8 і новіші (Windows, Linux, macOS) |

Демо-застосунок збирається під `net8.0` (з `RollForward=Major`, тож запускається і на .NET 9/10)
та `net48` (.NET Framework, лише Windows). Перевірено обидва варіанти.

## Структура

```
ProgRender.slnx
src/ProgRender.Avalonia3D/        бібліотека
  Controls/Viewport3D.cs          контрол-контейнер сцени
  Controls/OrbitCameraController  керування камерою мишею
  Media3D/                        об'єктна модель сцени, математика, MeshFactory, ObjReader
  Rendering/SoftwareRenderer.cs   растеризатор
samples/ProgRender.Demo/          демо-застосунок
```

## Збірка та запуск

```
dotnet build ProgRender.slnx -c Release
dotnet run --project samples/ProgRender.Demo -c Release -f net8.0
```

Демо також має режим самоперевірки: `ProgRender.Demo --snapshot out.png` рендерить кадр
1280x720 у файл і завершується.

## Використання в XAML

```xml
<Window xmlns:p3d="https://github.com/progrender/avalonia3d" ...>
  <p3d:Viewport3D Background="Black" p3d:OrbitCameraController.IsEnabled="True">
    <p3d:Viewport3D.Camera>
      <p3d:PerspectiveCamera Position="0,0,4" LookDirection="0,0,-1" UpDirection="0,1,0" FieldOfView="60" />
    </p3d:Viewport3D.Camera>

    <p3d:ModelVisual3D>
      <p3d:ModelVisual3D.Content>
        <p3d:Model3DGroup>
          <p3d:AmbientLight Color="#404040" />
          <p3d:DirectionalLight Color="White" Direction="-1,-1,-2" />
          <p3d:GeometryModel3D>
            <p3d:GeometryModel3D.Geometry>
              <p3d:MeshGeometry3D Positions="0,0,0 1,0,0 0,1,0" TriangleIndices="0,1,2" />
            </p3d:GeometryModel3D.Geometry>
            <p3d:GeometryModel3D.Material>
              <p3d:MaterialGroup>
                <p3d:DiffuseMaterial Brush="Red" />
                <p3d:SpecularMaterial Brush="White" SpecularPower="40" />
              </p3d:MaterialGroup>
            </p3d:GeometryModel3D.Material>
          </p3d:GeometryModel3D>
        </p3d:Model3DGroup>
      </p3d:ModelVisual3D.Content>
    </p3d:ModelVisual3D>
  </p3d:Viewport3D>
</Window>
```

## Використання з коду

```csharp
var mesh = MeshFactory.CreateSphere(new Point3D(0, 0, 0), 1, 48, 24);   // або ObjReader.Load("model.obj")
var model = new GeometryModel3D(mesh, new DiffuseMaterial(new ImageBrush(bitmap)));
viewport.Children.Add(new ModelVisual3D(model));
viewport.Children.Add(new ModelVisual3D(new DirectionalLight(Colors.White, new Vector3D(-1, -1, -1))));
viewport.Camera = new PerspectiveCamera(new Point3D(0, 0, 5), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), 45);

model.Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), 30));
// Будь-яка зміна властивостей сцени автоматично перемальовує Viewport3D.
```

> Вектори — це стандартний тип `Avalonia.Vector3D` (простір імен `Avalonia`), тож конфлікту імен
> немає. Операції, яких у ньому бракує, є в `Vector3DMath`: `a.Cross(b)`, `v.Normalized()`,
> `v.LengthSquared()`, `a.AngleTo(b)`, `Vector3DMath.CrossProduct/DotProduct/AngleBetween`.
> Множення на скаляр пишіть як `v * s` (форми `s * v` і `v / s` тип не підтримує).

## Склад бібліотеки

**Контроли:** `Viewport3D` (Camera, Children, Background, Supersampling, EnableParallelRendering,
HitTest, RenderToBitmap, FrameRendered), `OrbitCameraController`.

**Візуальні об'єкти та моделі:** `ModelVisual3D` (Content, Children, Transform), `GeometryModel3D`
(Geometry, Material, BackMaterial), `Model3DGroup`.

**Геометрія:** `MeshGeometry3D` (Positions, TriangleIndices, Normals, TextureCoordinates).
Якщо нормалі не задано, вони обчислюються автоматично. Якщо не задано TriangleIndices, вершини
беруться послідовними трійками.

**Матеріали:** `DiffuseMaterial` (Brush, Color, AmbientColor), `SpecularMaterial` (Brush, Color,
SpecularPower), `EmissiveMaterial`, `MaterialGroup`. `SolidColorBrush` дає суцільний колір, а
будь-який інший пензель (`ImageBrush`, градієнти, `VisualBrush`) накладається як текстура.

**Світло:** `AmbientLight`, `DirectionalLight` (Direction), `PointLight` (Position, Range,
Constant/Linear/QuadraticAttenuation), `SpotLight` (+ Direction, InnerConeAngle, OuterConeAngle).

**Камери:** `PerspectiveCamera` (FieldOfView), `OrthographicCamera` (Width), `MatrixCamera`
(ViewMatrix, ProjectionMatrix). У ProjectionCamera є Position, LookDirection, UpDirection,
NearPlaneDistance (типово 0.125), FarPlaneDistance (типово +∞).

**Перетворення:** `TranslateTransform3D`, `ScaleTransform3D`, `RotateTransform3D` +
`AxisAngleRotation3D`, `MatrixTransform3D`, `Transform3DGroup`.

**Допоміжне:** `Point3D`, `Matrix3D` (конвенція вектора-рядка, як у WPF), `Vector3DMath`,
`MeshFactory` (Box/Cube, Sphere, Cylinder, Cone, Torus, Plane, Surface y=f(x,z)),
`ObjReader` (Wavefront OBJ), `SoftwareRenderer` (можна використовувати без контрола для
рендерингу у буфер пікселів).

## Можливості растеризатора

- z-буфер, відсікання по передній площині в однорідних координатах;
- перспективно-коректна інтерполяція атрибутів;
- попіксельне освітлення (модель Блінна–Фонга для відблисків);
- лицьові грані — обхід вершин проти годинникової стрілки; зворотні малюються лише з `BackMaterial`;
- прозорість (альфа кольору/пензля/текстури): прозорі трикутники сортуються ззаду наперед;
- білінійна фільтрація текстур із повторенням;
- згладжування суперсемплінгом (`Supersampling` = 1…4);
- багатопотокова растеризація смугами рядків;
- визначення моделі під курсором (`Viewport3D.HitTest`).

## Відмінності від WPF

- Текстурні координати відображаються на пензель напряму: (0,0) — лівий верхній кут, (1,1) —
  правий нижній, за межами текстура повторюється (у WPF — відносно обмежувального прямокутника).
- У XAML значення `TriangleIndices` розділяйте **комами** (`"0,1,2, 2,3,0"`). Для цілочисельних
  колекцій компілятор XAML Avalonia сам розбиває рядок лише по комах. `Positions`, `Normals` і
  `TextureCoordinates` приймають і пробіли.
- 3D-об'єкти походять від `StyledElement`, тому `x:Name` працює як для звичайних контролів
  (генерується поле). Але DataContext в 3D-об'єкти не успадковується: для прив'язок
  використовуйте `ElementName`/`x:Reference` або код.
