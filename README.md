# ProgRender.Avalonia3D

[![NuGet](https://img.shields.io/nuget/v/ProgRender.Avalonia3D.svg)](https://www.nuget.org/packages/ProgRender.Avalonia3D)
[![Downloads](https://img.shields.io/nuget/dt/ProgRender.Avalonia3D.svg)](https://www.nuget.org/packages/ProgRender.Avalonia3D)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

**[Українська](#українська) | [English](#english)**

---

## Українська

Бібліотека контролів для **Avalonia 11**, що виконує **програмний (CPU) рендеринг 3D-мешів**.
Об'єктна модель повторює описану в WPF (Viewport3D → ModelVisual3D → GeometryModel3D →
MeshGeometry3D + Material; світло; камери). Вивід растеризується власним рушієм без GPU/OpenGL,
тому працює всюди, де працює Avalonia.

### Цільові платформи

| TFM | Де працює |
|---|---|
| `netstandard2.0` | .NET Framework 4.6.2+ (Windows), Mono |
| `net8.0` | .NET 8 і новіші (Windows, Linux, macOS) |

Демо-застосунок збирається під `net8.0` (з `RollForward=Major`, тож запускається і на .NET 9/10)
та `net48` (.NET Framework, лише Windows). Перевірено обидва варіанти.

### Структура

```
ProgRender.slnx
src/ProgRender.Avalonia3D/        бібліотека
  Controls/Viewport3D.cs          контрол-контейнер сцени
  Controls/OrbitCameraController  керування камерою мишею
  Media3D/                        об'єктна модель сцени, математика, MeshFactory, ObjReader
  Rendering/SoftwareRenderer.cs   растеризатор
samples/ProgRender.Demo/          демо-застосунок
```

### Збірка та запуск

```
dotnet build ProgRender.slnx -c Release
dotnet run --project samples/ProgRender.Demo -c Release -f net8.0
```

Демо також має режим самоперевірки: `ProgRender.Demo --snapshot out.png` рендерить кадр
1280x720 у файл і завершується.

### Використання в XAML

```xml
<Window xmlns:p3d="https://github.com/viachpaliy/ProgRender" ...>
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

### Використання з коду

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

### Склад бібліотеки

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

### Можливості растеризатора

- z-буфер, відсікання по передній площині в однорідних координатах;
- перспективно-коректна інтерполяція атрибутів;
- попіксельне освітлення (модель Блінна–Фонга для відблисків);
- лицьові грані — обхід вершин проти годинникової стрілки; зворотні малюються лише з `BackMaterial`;
- прозорість (альфа кольору/пензля/текстури): прозорі трикутники сортуються ззаду наперед;
- білінійна фільтрація текстур із повторенням;
- згладжування суперсемплінгом (`Supersampling` = 1…4);
- багатопотокова растеризація смугами рядків;
- визначення моделі під курсором (`Viewport3D.HitTest`).

### Відмінності від WPF

- Текстурні координати відображаються на пензель напряму: (0,0) — лівий верхній кут, (1,1) —
  правий нижній, за межами текстура повторюється (у WPF — відносно обмежувального прямокутника).
- У XAML значення `TriangleIndices` розділяйте **комами** (`"0,1,2, 2,3,0"`). Для цілочисельних
  колекцій компілятор XAML Avalonia сам розбиває рядок лише по комах. `Positions`, `Normals` і
  `TextureCoordinates` приймають і пробіли.
- 3D-об'єкти походять від `StyledElement`, тому `x:Name` працює як для звичайних контролів
  (генерується поле). Але DataContext в 3D-об'єкти не успадковується: для прив'язок
  використовуйте `ElementName`/`x:Reference` або код.

### Ліцензія

Поширюється за ліцензією MIT. Повний текст — у файлі `LICENSE` у корені репозиторію.

---

## English

A control library for **Avalonia 11** that performs **software (CPU) rendering of 3D meshes**.
The object model follows the one in WPF (Viewport3D → ModelVisual3D → GeometryModel3D →
MeshGeometry3D + Material; lights; cameras). Output is rasterized by a built-in engine with no
GPU/OpenGL, so it works wherever Avalonia works.

### Target platforms

| TFM | Runs on |
|---|---|
| `netstandard2.0` | .NET Framework 4.6.2+ (Windows), Mono |
| `net8.0` | .NET 8 and later (Windows, Linux, macOS) |

The demo app builds for `net8.0` (with `RollForward=Major`, so it also runs on .NET 9/10)
and `net48` (.NET Framework, Windows only). Both variants have been tested.

### Layout

```
ProgRender.slnx
src/ProgRender.Avalonia3D/        the library
  Controls/Viewport3D.cs          scene container control
  Controls/OrbitCameraController  mouse camera control
  Media3D/                        scene object model, math, MeshFactory, ObjReader
  Rendering/SoftwareRenderer.cs   rasterizer
samples/ProgRender.Demo/          demo app
```

### Build and run

```
dotnet build ProgRender.slnx -c Release
dotnet run --project samples/ProgRender.Demo -c Release -f net8.0
```

The demo also has a self-check mode: `ProgRender.Demo --snapshot out.png` renders a
1280x720 frame to a file and exits.

### Usage in XAML

```xml
<Window xmlns:p3d="https://github.com/viachpaliy/ProgRender" ...>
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

### Usage from code

```csharp
var mesh = MeshFactory.CreateSphere(new Point3D(0, 0, 0), 1, 48, 24);   // or ObjReader.Load("model.obj")
var model = new GeometryModel3D(mesh, new DiffuseMaterial(new ImageBrush(bitmap)));
viewport.Children.Add(new ModelVisual3D(model));
viewport.Children.Add(new ModelVisual3D(new DirectionalLight(Colors.White, new Vector3D(-1, -1, -1))));
viewport.Camera = new PerspectiveCamera(new Point3D(0, 0, 5), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), 45);

model.Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), 30));
// Any change to scene properties automatically redraws the Viewport3D.
```

> Vectors use the standard `Avalonia.Vector3D` type (namespace `Avalonia`), so there is no name
> clash. Operations it lacks are in `Vector3DMath`: `a.Cross(b)`, `v.Normalized()`,
> `v.LengthSquared()`, `a.AngleTo(b)`, `Vector3DMath.CrossProduct/DotProduct/AngleBetween`.
> Write scalar multiplication as `v * s` (the type does not support `s * v` or `v / s`).

### Library contents

**Controls:** `Viewport3D` (Camera, Children, Background, Supersampling, EnableParallelRendering,
HitTest, RenderToBitmap, FrameRendered), `OrbitCameraController`.

**Visuals and models:** `ModelVisual3D` (Content, Children, Transform), `GeometryModel3D`
(Geometry, Material, BackMaterial), `Model3DGroup`.

**Geometry:** `MeshGeometry3D` (Positions, TriangleIndices, Normals, TextureCoordinates).
Normals are computed automatically when not set. When TriangleIndices is not set, vertices
are taken as consecutive triples.

**Materials:** `DiffuseMaterial` (Brush, Color, AmbientColor), `SpecularMaterial` (Brush, Color,
SpecularPower), `EmissiveMaterial`, `MaterialGroup`. A `SolidColorBrush` gives a solid color; any
other brush (`ImageBrush`, gradients, `VisualBrush`) is applied as a texture.

**Lights:** `AmbientLight`, `DirectionalLight` (Direction), `PointLight` (Position, Range,
Constant/Linear/QuadraticAttenuation), `SpotLight` (+ Direction, InnerConeAngle, OuterConeAngle).

**Cameras:** `PerspectiveCamera` (FieldOfView), `OrthographicCamera` (Width), `MatrixCamera`
(ViewMatrix, ProjectionMatrix). ProjectionCamera has Position, LookDirection, UpDirection,
NearPlaneDistance (default 0.125), FarPlaneDistance (default +∞).

**Transforms:** `TranslateTransform3D`, `ScaleTransform3D`, `RotateTransform3D` +
`AxisAngleRotation3D`, `MatrixTransform3D`, `Transform3DGroup`.

**Helpers:** `Point3D`, `Matrix3D` (row-vector convention, as in WPF), `Vector3DMath`,
`MeshFactory` (Box/Cube, Sphere, Cylinder, Cone, Torus, Plane, Surface y=f(x,z)),
`ObjReader` (Wavefront OBJ), `SoftwareRenderer` (usable without the control to render
into a pixel buffer).

### Rasterizer features

- z-buffer, near-plane clipping in homogeneous coordinates;
- perspective-correct attribute interpolation;
- per-pixel lighting (Blinn–Phong model for highlights);
- front faces use counter-clockwise winding; back faces are drawn only with `BackMaterial`;
- transparency (color/brush/texture alpha): transparent triangles are sorted back to front;
- bilinear texture filtering with wrapping;
- supersampling anti-aliasing (`Supersampling` = 1…4);
- multithreaded rasterization in row bands;
- picking the model under the cursor (`Viewport3D.HitTest`).

### Differences from WPF

- Texture coordinates map to the brush directly: (0,0) is the top-left corner, (1,1) the
  bottom-right, and the texture repeats outside that range (WPF maps relative to the bounding box).
- In XAML, separate `TriangleIndices` values with **commas** (`"0,1,2, 2,3,0"`). For integer
  collections the Avalonia XAML compiler splits the string itself, on commas only. `Positions`,
  `Normals` and `TextureCoordinates` also accept spaces.
- 3D objects derive from `StyledElement`, so `x:Name` works as it does for ordinary controls
  (a field is generated). DataContext is not inherited by 3D objects, though: for bindings
  use `ElementName`/`x:Reference` or code.

### License

Distributed under the MIT License. See the `LICENSE` file in the repository root for the full text.
