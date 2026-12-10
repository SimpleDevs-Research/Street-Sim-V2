# Unity pack: livestreet-20s

Raw reconstruction data for rebuilding this clip in Unity: the environment, the filmer camera's motion and the pedestrians.

## Files

- `livestreet-20s_scene.glb`: environment + animated pedestrians (skeleton + oriented floor root) + animated filmer camera; one animation, 'Replay'. Import with glTFast.
- `livestreet-20s_environment.glb`: environment mesh only (vertex colours as COLOR_0, KHR_materials_unlit)
- `livestreet-20s_camera.csv`: filmer camera per frame: position, rotation quaternion (Unity x,y,z,w), forward vector, vertical field of view
- `livestreet-20s_pedestrians.csv`: per track per frame: floor root position (pos_y = 0), yaw, speed
- `livestreet-20s_keypoints.csv`: per track per frame: 3D body keypoints (COCO-17 + chest), 'plane' method
- `livestreet-20s_check.jpg` / `livestreet-20s_check.txt`: the scene GLB rendered from the replayed camera over real frames, and the gap between the mesh floor and the floor the pedestrians stand on
- `livestreet-20s_source.mp4`: the source clip (time 0 of the data = 0 s into it)
- `ground_frame_exports/`: the same data in the pipeline's own ground frame (x = heading, y = left, z = up, right-handed), with every derived column (speeds, headings, depth-method keypoints, merged tracks); each CSV has a JSON sidecar describing its columns

## Coordinates (all CSVs and the GLBs after glTFast import)

- system: Unity: left-handed, +X = filmer's right, +Y = up, +Z = filmer's overall heading; the GLB lands in the same frame after glTFast import
- origin: on the floor below the filmer's first camera position
- units: approximate metres; scale from the assumed phone height of 1.45 m
- floor: fitted ground plane at y = 0
- yaw deg: rotation about +Y, clockwise seen from above, 0 = +Z, in (-180, 180] (Quaternion.Euler(0, yaw, 0))
- camera rotation: Unity camera convention: local +Z forward, +Y up

## Timing

- 100 frames at 5 fps, 19.8 s; `time_s` = (frame - 1) / fps
- source clip time = 0 + time_s, in the source clip

## Camera

- width_px: 1920
- height_px: 1080
- focal_px: 1543.3512150700167
- cx_px: 960.0
- cy_px: 540.0
- vfov_deg: 38.569
- hfov_deg: 63.765
- model_id: 2
- radial_k1: 0.006595193336211055

## Environment

- frames_fused: 42
- min_r2: 0.8
- every: 1
- voxel_m: 0.05
- max_depth_m: 15.0
- triangles: 399999
- seen from one side only (the filmer's path): looks right from that path, poor from elsewhere
- rows of `pedestrians.csv` / `keypoints.csv` exist only for frames where that person was tracked
