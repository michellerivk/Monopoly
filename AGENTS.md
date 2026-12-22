# Project instructions

- Assume the Unity Editor is already open for this project.
- Do not launch Unity, use Unity batch mode, or create a duplicate Unity project for testing.
- Edit project files on disk and let the open Editor import and compile them.
- Do not automate saving scenes or assets through the Unity Editor unless the user explicitly asks for it.
- Follow SOLID for every code you write

## Author Unity objects before Play Mode

- Do not create or instantiate Unity GameObjects, components, or UI elements at runtime. This applies to all object types, including panels, controls, lists, and objects sourced from prefabs.
- Author objects in a scene or prefab, place the prefab instances in the scenes that use them, and wire their references in the Inspector. Keep the hierarchy and layout editable in Unity.
- At runtime, reuse the authored objects. Show, hide, populate, and animate them in place.
