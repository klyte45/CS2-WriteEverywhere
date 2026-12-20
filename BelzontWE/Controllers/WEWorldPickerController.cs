using Belzont.Interfaces;
using Belzont.Utils;
using Colossal.Entities;
using Game.Buildings;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using Game.Rendering;
using Game.SceneFlow;
using Game.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;
using UnityEngine;

namespace BelzontWE
{
    public partial class WEWorldPickerController : ComponentSystemBase, IBelzontBindable
    {
        private const string PREFIX = "wpicker.";

        #region UI Bindings
        private Action<string, object[]> m_eventCaller;
        private Action<string, Delegate> m_callBinder;
        private WETextDataBaseController[] m_baseControllers;
        private NameSystem m_nameSystem;
        private PrefabSystem m_prefabSystem;
        private WETemplateManager m_templateManager;

        public void SetupCallBinder(Action<string, Delegate> callBinder)
        {
            m_callBinder = callBinder;
            callBinder($"{PREFIX}getItemsAvailable", GetItemsAvailable);
            callBinder($"{PREFIX}toolPrecisions", () => WEWorldPickerTool.precisionIdx);
            callBinder($"{PREFIX}enableTool", OnEnableTool);
            callBinder($"{PREFIX}addItem", AddItem);
            callBinder($"{PREFIX}removeItem", RemoveItem);
            callBinder($"{PREFIX}changeParent", ChangeParent);
            callBinder($"{PREFIX}cloneAsChild", CloneAsChild);
            callBinder($"{PREFIX}dumpBris", DumpBris);
            callBinder($"{PREFIX}debugAvailable", DebugAvailable);
            callBinder($"{PREFIX}getBuildingTree", GetBuildingTree);
            if (m_eventCaller != null) InitValueBindings();
        }

        private struct BuildingTreeWe
        {
            public enum NodeType
            {
                UNKNOWN,
                ROOT,
                UPGRADE,
                ATTACHMENT,
                SUBOBJECT,
            }

            public Entity entity;
            public string name;
            public string prefabName;
            public NodeType nodeType;
            public List<BuildingTreeWe> children;
            public BuildingTreeWe(Entity e, string n, string prefabName, NodeType type)
            {
                entity = e;
                name = n;
                children = new();
                nodeType = type;
                this.prefabName = prefabName;
            }
        }

        private BuildingTreeWe GetBuildingTree(Entity startElement)
        {
            var element = startElement;
        startLoop:
            while (EntityManager.TryGetComponent<Owner>(element, out var owner))
            {
                element = owner.m_Owner;
            }
            if (EntityManager.TryGetComponent<Attached>(element, out var attached))
            {
                element = attached.m_Parent;
                goto startLoop;
            }
            HashSet<Entity> control = new HashSet<Entity>();
            var iterationResult = IterateElementTree(element, BuildingTreeWe.NodeType.ROOT, control);
            if (!control.Contains(startElement))
            {
                control.Clear();
                return IterateElementTree(startElement, BuildingTreeWe.NodeType.ROOT, control);
            }
            return iterationResult;
        }

        private BuildingTreeWe IterateElementTree(Entity element, BuildingTreeWe.NodeType nodeType, HashSet<Entity> control)
        {
            control.Add(element);
            var prefabName = EntityManager.TryGetComponent(element, out PrefabRef prefabRef) ? m_prefabSystem.GetPrefabName(prefabRef) : default;
            var result = new BuildingTreeWe(element, m_nameSystem.GetName(element).Translate(), prefabName, nodeType);
            if (EntityManager.TryGetBuffer<InstalledUpgrade>(element, true, out var buffer))
            {
                foreach (var upgrade in buffer)
                {
                    if (!control.Contains(upgrade.m_Upgrade))
                        result.children.Add(IterateElementTree(upgrade.m_Upgrade, BuildingTreeWe.NodeType.UPGRADE, control));
                }
            }
            //if (EntityManager.TryGetBuffer<SubObject>(element, true, out var objBuffer))
            //{
            //    foreach (var subObject in objBuffer)
            //    {
            //        if (!control.Contains(subObject.m_SubObject))
            //            result.children.Add(IterateElementTree(subObject.m_SubObject, EntityManager.HasComponent<Attached>(subObject.m_SubObject) ? BuildingTreeWe.NodeType.ATTACHMENT : BuildingTreeWe.NodeType.SUBOBJECT, control));
            //    }
            //}
            //result.children = result.children.OrderBy(x => x.nodeType).ToList();
            return result;
        }

        private bool DebugAvailable()
        {
#if DEBUG
            return true;
#else
            return false;
#endif
        }

        private void DumpBris()
        {
            WERendererSystem.dumpNextFrame = true;
        }

        public void SetupCaller(Action<string, object[]> eventCaller)
        {
            m_eventCaller = eventCaller;
            if (m_callBinder != null) InitValueBindings();
        }

        public void SetupEventBinder(Action<string, Delegate> eventBinder)
        {
        }

        #endregion

        #region UI Calls Fn

        private string[] GetItemsAvailable()
        {
            if (CurrentEntity.Value == Entity.Null)
            {
                return null;
            }
            if (!EntityManager.TryGetBuffer<WESubTextRef>(CurrentEntity.Value, true, out var buffer))
            {
                return new string[0];
            }
            var result = new List<string>(buffer.Length);
            for (int i = 0; i < buffer.Length; i++)
            {
                var sub = buffer[i].m_weTextData;
                if (!WELayoutUtility.IsEntityAlive(sub, EntityManager)) continue;
                if (!EntityManager.TryGetComponent<WETextDataMain>(sub, out var main)) continue;
                result.Add($"{main.ItemName.ToString().TrimToNull() ?? "N/A"}");
            }
            return result.ToArray();
        }


        private bool ChangeParent(Entity sourceLayoutEntity, Entity newParent)
        {
            if (!EntityManager.TryGetComponent<WETextDataMain>(sourceLayoutEntity, out var weData))
                return false;
            if (weData.ParentEntity == newParent)
                return true;
            if (newParent == sourceLayoutEntity || IsLayoutDescendantOf(sourceLayoutEntity, newParent))
                return false;
            if (weData.TargetEntity != newParent
                && (!EntityManager.TryGetComponent<WETextDataMain>(newParent, out var weDataParent)
                    || weDataParent.TargetEntity != weData.TargetEntity))
                return false;
            if (!EntityManager.TryGetBuffer<WESubTextRef>(weData.ParentEntity, false, out var oldParentBuff))
                return false;
            if (!EntityManager.HasBuffer<WESubTextRef>(newParent))
                EntityManager.AddBuffer<WESubTextRef>(newParent);
            if (!RemoveSubItemRef(oldParentBuff, sourceLayoutEntity, destroy: false))
                return false;
            var newBuff = EntityManager.GetBuffer<WESubTextRef>(newParent, false);
            newBuff.Add(new WESubTextRef { m_weTextData = sourceLayoutEntity });
            if (!weData.SetNewParent(newParent, EntityManager))
                return false;
            EntityManager.SetComponentData(sourceLayoutEntity, weData);
            WELayoutUtility.MarkGamePropRefreshInSubtree(sourceLayoutEntity, EntityManager);
            ReloadTree();
            CurrentSubEntity.ChangeValueWithEffects(sourceLayoutEntity);
            return true;
        }

        /// <summary>
        /// True when <paramref name="candidate"/> is the source layout node or nested under it (invalid cut-paste target).
        /// </summary>
        private bool IsLayoutDescendantOf(Entity sourceLayoutEntity, Entity candidate)
        {
            if (candidate == sourceLayoutEntity)
                return true;
            var parentCheck = candidate;
            for (var depth = 0; depth < 256 && EntityManager.TryGetComponent<WETextDataMain>(parentCheck, out var data); depth++)
            {
                if (data.ParentEntity == sourceLayoutEntity)
                    return true;
                parentCheck = data.ParentEntity;
                if (parentCheck == Entity.Null || !WELayoutUtility.IsEntityAlive(parentCheck, EntityManager))
                    break;
            }
            return false;
        }


        private bool CloneAsChild(Entity sourceLayoutEntity, Entity newParent)
        {
            if (!EntityManager.HasComponent<WETextDataMain>(sourceLayoutEntity)) return false;
            if (!EntityManager.HasBuffer<WESubTextRef>(newParent))
            {
                EntityManager.AddBuffer<WESubTextRef>(newParent);
            }
            var newTarget = EntityManager.TryGetComponent<WETextDataMain>(newParent, out var mainParent) ? mainParent.TargetEntity : newParent;
            var newEntity = WELayoutUtility.DoCreateLayoutItem(XmlUtils.CloneViaXml(WETextDataXmlTree.FromEntity(sourceLayoutEntity, EntityManager)), newParent, newTarget, EntityManager);
            WELayoutUtility.MarkGamePropRefreshInSubtree(newEntity, EntityManager);
            ReloadTree();
            CurrentSubEntity.ChangeValueWithEffects(newEntity);
            return true;
        }

        private void OnEnableTool(Entity e)
        {
            var wpt = World.GetExistingSystemManaged<WEWorldPickerTool>();
            wpt.Select(e);
        }

        #endregion

        #region Bindings settings

        private bool m_initialized = false;
        public MultiUIValueBinding<WETextItemResume[]> CurrentTree { get; private set; }
        public MultiUIValueBinding<Entity> CurrentSubEntity { get; private set; }
        public MultiUIValueBinding<Entity> CurrentEntity { get; private set; }
        public MultiUIValueBinding<int> MouseSensibility { get; private set; }
        public MultiUIValueBinding<int> CurrentPlaneMode { get; private set; }
        public MultiUIValueBinding<int> CurrentMoveMode { get; private set; }
        public MultiUIValueBinding<bool> CurrentItemIsValid { get; private set; }
        public MultiUIValueBinding<bool> CameraLocked { get; private set; }
        public MultiUIValueBinding<bool> CameraRotationLocked { get; private set; }
        public MultiUIValueBinding<bool> ShowProjectionCube { get; private set; }
        public MultiUIValueBinding<float> PlaneTilt { get; private set; }
        public MultiUIValueBinding<string[]> FontList { get; private set; }
        public MultiUIValueBinding<int> CurrentInstanceIdx { get; private set; }
        public MultiUIValueBinding<bool> IsMoveableGeometry { get; private set; }
        private void InitValueBindings()
        {
            if (m_initialized) return;
            CurrentSubEntity = new(default, $"{PREFIX}{nameof(CurrentSubEntity)}", m_eventCaller, m_callBinder);
            CurrentTree = new(default, $"{PREFIX}{nameof(CurrentTree)}", m_eventCaller, m_callBinder);
            CurrentEntity = new(default, $"{PREFIX}{nameof(CurrentEntity)}", m_eventCaller, m_callBinder);

            CurrentItemIsValid = new(default, $"{PREFIX}{nameof(CurrentItemIsValid)}", m_eventCaller, m_callBinder);
            CurrentPlaneMode = new(default, $"{PREFIX}{nameof(CurrentPlaneMode)}", m_eventCaller, m_callBinder, (x, _) => x % 6); // WEWorldPickerTool.ToolEditMode Count
            CurrentMoveMode = new(default, $"{PREFIX}{nameof(CurrentMoveMode)}", m_eventCaller, m_callBinder, (x, _) => x % 3); // All, Horizontal, Vertical

            MouseSensibility = new(6, $"{PREFIX}{nameof(MouseSensibility)}", m_eventCaller, m_callBinder, (x, _) => x % WEWorldPickerTool.precisionIdx.Length);
            CameraLocked = new(default, $"{PREFIX}{nameof(CameraLocked)}", m_eventCaller, m_callBinder);
            CameraRotationLocked = new(default, $"{PREFIX}{nameof(CameraRotationLocked)}", m_eventCaller, m_callBinder);
            ShowProjectionCube = new(true, $"{PREFIX}{nameof(ShowProjectionCube)}", m_eventCaller, m_callBinder);
            FontList = new(default, $"{PREFIX}{nameof(FontList)}", m_eventCaller, m_callBinder);
            PlaneTilt = new(22.5f, $"{PREFIX}{nameof(PlaneTilt)}", m_eventCaller, m_callBinder, (x, _) => Math.Clamp(x, -45, 45)); // All, Horizontal, Vertical
            CurrentInstanceIdx = new(0, $"{PREFIX}{nameof(CurrentInstanceIdx)}", m_eventCaller, m_callBinder, (x, _) => Math.Max(0, x));
            IsMoveableGeometry = new(false, $"{PREFIX}{nameof(IsMoveableGeometry)}", m_eventCaller, m_callBinder, isReadOnlyForUI: true);
            CurrentSubEntity.OnScreenValueChanged += (x) => OnCurrentItemChanged();
            FontList.Value = [.. FontServer.Instance.GetLoadedFontsNames(), .. m_templateManager.ListAllFontsMapped()];
            FontList.UpdateUIs();

            FontServer.Instance.OnFontsLoadedChanged += () =>
            {
                if (GameManager.instance.isGameLoading)
                    return;
                FontList.Value = [.. FontServer.Instance.GetLoadedFontsNames(), .. m_templateManager.ListAllFontsMapped()];
                FontList.UpdateUIs();
            };
            CurrentEntity.OnScreenValueChanged += (x) =>
            {
                m_executionQueue.Enqueue(() =>
                {
                    CurrentEntity.Value = x;
                    CurrentSubEntity.Value = Entity.Null;
                    IsMoveableGeometry.Value = EntityManager.HasComponent<InterpolatedTransform>(x);
                    OnCurrentItemChanged();
                });
            };


            m_initialized = true;
        }

        public void ForceReload()
        {
            if (IsValidEditingItem())
            {
                m_executionQueue.Enqueue(() => OnCurrentItemChanged(CurrentSubEntity.Value));
            }
        }

        private void OnCurrentItemChanged(Entity entity)
        {
            m_baseControllers ??= ReflectionUtils.GetInterfaceImplementations(typeof(WETextDataBaseController), new[] { GetType().Assembly }).Select(x => World.GetOrCreateSystemManaged(x) as WETextDataBaseController).ToArray();
            foreach (var controller in m_baseControllers)
            {
                controller.OnCurrentItemChanged(entity);
            }
        }

        #endregion

        #region Queue actions

        private readonly Queue<System.Action> m_executionQueue = new();

        internal void MarkItemDirtyForRendering(Entity subEntity)
        {
            if (!WELayoutUtility.IsEntityAlive(subEntity, EntityManager)) return;
            if (!EntityManager.TryGetComponent<WETextDataMesh>(subEntity, out var mesh)) return;

            // UI edits must re-run formula eval immediately (bypass freeze + update interval).
            if (EntityManager.TryGetComponent<WETextDataMain>(subEntity, out var main))
            {
                main.nextUpdateFrame = 0;
                EntityManager.SetComponentData(subEntity, main);
                var dirty = new WETextDataDirtyFormulae
                {
                    geometry = main.TargetEntity,
                    vars = default
                };
                if (EntityManager.HasComponent<WETextDataDirtyFormulae>(subEntity))
                {
                    EntityManager.SetComponentData(subEntity, dirty);
                    EntityManager.SetComponentEnabled<WETextDataDirtyFormulae>(subEntity, true);
                }
                else
                {
                    EntityManager.AddComponentData(subEntity, dirty);
                }
            }

            if (mesh.TextType == WESimulationTextType.GameProp)
            {
                EntityManager.SafeSetComponentEnabled<WEWaitingGamePropRendering>(subEntity);
                return;
            }

            EntityManager.SafeSetComponentEnabled<WEWaitingRendering>(subEntity);
            if (EntityManager.HasComponent<WEWaitingGamePropRendering>(subEntity)) EntityManager.SetComponentEnabled<WEWaitingGamePropRendering>(subEntity, false);
        }

        /// <summary>
        /// Transform offset/rotation/scale/pivot are consumed live in DrawTree.
        /// Only GameProp needs a refresh so spawned sub-objects follow the new transform.
        /// Do not enable WaitingRendering / DirtyFormulae here — that regenerates text BRI and causes move flicker.
        /// </summary>
        internal void MarkTransformChanged(Entity subEntity)
        {
            if (!WELayoutUtility.IsEntityAlive(subEntity, EntityManager)) return;
            WELayoutUtility.MarkGamePropRefreshInSubtree(subEntity, EntityManager);
            MarkNineSliceMeshRebuildIfNeeded(subEntity);
        }

        internal void MarkNineSliceMeshRebuildIfNeeded(Entity subEntity)
        {
            if (!WELayoutUtility.IsEntityAlive(subEntity, EntityManager)) return;
            if (!EntityManager.TryGetComponent<WETextDataMesh>(subEntity, out var mesh)
                || mesh.TextType != WESimulationTextType.NineSlice)
                return;
            mesh.MarkDirty();
            EntityManager.SetComponentData(subEntity, mesh);
            EntityManager.SafeSetComponentEnabled<WEWaitingRendering>(subEntity);
        }

        internal void EnqueueModification<T, W>(T newVal, Func<T, W, W> x, bool markForRendering = true) where W : unmanaged, IComponentData
        {
            if (IsValidEditingItem())
            {
                var subEntity = CurrentSubEntity.Value;
                m_executionQueue.Enqueue(() =>
                {
                    if (!WELayoutUtility.IsEntityAlive(subEntity, EntityManager)) return;
                    if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"CurrentSubEntity => {subEntity}");
                    var currentItem = EntityManager.GetComponentData<W>(subEntity);
                    //  if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"x = {x}; CurrentSubEntity = {currentItem.ItemName}");
                    currentItem = x(newVal, currentItem);
                    EntityManager.SetComponentData(subEntity, currentItem);
                    if (markForRendering) MarkItemDirtyForRendering(subEntity);
                });
            }
        }

        internal void EnqueueAction(System.Action action)
        {
            if (action is null || !IsValidEditingItem()) return;
            m_executionQueue.Enqueue(() =>
            {
                if (!IsValidEditingItem()) return;
                action();
            });
        }

        private void DoWithBuffer<T>(Entity parent, Action<DynamicBuffer<T>> task) where T : unmanaged, IBufferElementData
        {
            if (!WELayoutUtility.IsEntityAlive(parent, EntityManager))
            {
                if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"DoWithBuffer skipped: parent not alive ({parent})");
                return;
            }
            if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"!!ad  + {m_EndBarrier} | {parent}");
            if (!EntityManager.TryGetBuffer<T>(parent, false, out var buff))
            {
                buff = EntityManager.AddBuffer<T>(parent);
            }
            task(buff);
            var cmd = m_EndBarrier.CreateCommandBuffer();
            cmd.AddBuffer<T>(parent).CopyFrom(buff);
            cmd.AddComponent<BatchesUpdated>(parent);

        }


        private void AddItem(Entity parent)
        {
            if (CurrentEntity.Value != Entity.Null)
            {
                var targetParent = parent.Index == 0 ? CurrentEntity.Value : parent;
                var currentEntity = CurrentEntity.Value;
                m_executionQueue.Enqueue(() =>
                {
                    if (!WELayoutUtility.IsEntityAlive(targetParent, EntityManager) || !WELayoutUtility.IsEntityAlive(currentEntity, EntityManager))
                        return;
                    DoWithBuffer(targetParent,
                   (Action<DynamicBuffer<WESubTextRef>>)((buff) =>
                   {
                       var subref = new WESubTextRef
                       {
                           m_weTextData = EntityManager.CreateEntity(typeof(WEWaitingRendering))
                       };
                       EntityManager.AddComponentData(subref.m_weTextData, WETextDataMain.CreateDefault(currentEntity, targetParent));
                       EntityManager.AddComponentData(subref.m_weTextData, WETextDataMesh.CreateDefault(currentEntity, targetParent));
                       EntityManager.AddComponentData(subref.m_weTextData, WETextDataMaterial.CreateDefault(currentEntity, targetParent));
                       EntityManager.AddComponentData(subref.m_weTextData, WETextDataTransform.CreateDefault(currentEntity, targetParent));
                       EntityManager.AddComponent<WETextComponentValid>(subref.m_weTextData);
                       buff.Add(subref);
                       CurrentSubEntity.ChangeValueWithEffects(subref.m_weTextData);
                       UpdateTree();
                   }));
                });
            }
        }

        public void UpdateTree()
        {
            CurrentTree.Value = GetTextTreeForEntity(CurrentEntity.Value);
        }

        public enum TreeNavAction
        {
            NavNext = 0,
            NavPrev = 1,
            ToggleFold = 2,
            Delete = 3,
            FoldAll = 4,
            UnfoldAll = 5,
        }

        public void FireTreeNavAction(TreeNavAction action)
        {
            m_eventCaller?.Invoke($"{PREFIX}treeNavAction!", new object[] { (int)action });
        }

        private void RemoveItem()
        {
            if (IsValidEditingItem())
            {
                DoRemoveItem(CurrentSubEntity.Value);
            }
        }

        private void DoRemoveItem(Entity subEntity)
        {
            if (!WELayoutUtility.IsEntityAlive(subEntity, EntityManager)) return;
            if (!EntityManager.TryGetComponent<WETextDataMain>(subEntity, out var main)) return;
            var parentEntity = main.ParentEntity;
            m_executionQueue.Enqueue(() =>
            {
                if (!WELayoutUtility.IsEntityAlive(subEntity, EntityManager)) return;
                DoWithBuffer(parentEntity, (Action<DynamicBuffer<WESubTextRef>>)((buff) =>
                {
                    if (RemoveSubItemRef(buff, subEntity, true))
                    {
                        CurrentSubEntity.ChangeValueWithEffects(Entity.Null);
                        UpdateTree();
                    }
                }));
            });
        }
        #endregion

        #region Utility
        public bool IsValidEditingItem()
            => CurrentItemIsValid.Value = WELayoutUtility.IsEntityAlive(CurrentEntity.Value, EntityManager)
               && WELayoutUtility.IsEntityAlive(CurrentSubEntity.Value, EntityManager)
               && EntityManager.HasComponent<WETextDataMain>(CurrentSubEntity.Value);

        private WETextItemResume[] GetTextTreeForEntity(Entity e)
        {
            if (!WELayoutUtility.IsEntityAlive(e, EntityManager)) return Array.Empty<WETextItemResume>();
            if (!EntityManager.TryGetBuffer<WESubTextRef>(e, true, out var refSubs)) return Array.Empty<WETextItemResume>();
            var result = new List<WETextItemResume>(refSubs.Length);
            for (int i = 0; i < refSubs.Length; i++)
            {
                var sub = refSubs[i].m_weTextData;
                if (!WELayoutUtility.IsEntityAlive(sub, EntityManager)) continue;
                if (!EntityManager.TryGetComponent<WETextDataMain>(sub, out var data) || !EntityManager.TryGetComponent<WETextDataMesh>(sub, out var mesh)) continue;
                result.Add(new()
                {
                    name = data.ItemName.ToString(),
                    id = sub,
                    type = (int)mesh.TextType,
                    children = GetTextTreeForEntity(sub)
                });
            }
            return result.ToArray();
        }
        private bool RemoveSubItemRef(DynamicBuffer<WESubTextRef> buff, Entity subEntity, bool destroy)
        {
            for (int i = 0; i < buff.Length; i++)
            {
                if (buff[i].m_weTextData == subEntity)
                {
                    if (destroy)
                    {
                        if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"Destroy Entity! {subEntity} - subEntity (recursive)");
                        WELayoutUtility.MarkLayoutSubtreeDeleted(subEntity, EntityManager);
                    }

                    buff.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        private void InvalidateEditingSelectionIfStale()
        {
            var host = CurrentEntity.Value;
            if (host != Entity.Null && !WELayoutUtility.IsEntityAlive(host, EntityManager))
            {
                CurrentEntity.ChangeValueWithEffects(Entity.Null);
                CurrentSubEntity.ChangeValueWithEffects(Entity.Null);
                CurrentTree.Value = Array.Empty<WETextItemResume>();
                CurrentItemIsValid.Value = false;
                return;
            }

            var sub = CurrentSubEntity.Value;
            if (sub != Entity.Null && !WELayoutUtility.IsEntityAlive(sub, EntityManager))
            {
                CurrentSubEntity.ChangeValueWithEffects(Entity.Null);
                UpdateTree();
                CurrentItemIsValid.Value = false;
            }
        }

        public Matrix4x4 CurrentItemMatrix { get; private set; }
        public Entity CurrentItemMatrixEntity { get; private set; }

        internal void SetCurrentTargetMatrix(Entity currentEntity, Matrix4x4 transformMatrix)
        {
            if (transformMatrix.ValidTRS())
            {
                m_executionQueue.Enqueue(() =>
                {
                    CurrentItemMatrix = transformMatrix;
                    CurrentItemMatrixEntity = currentEntity;
                });
            }
        }

        internal void OnCurrentItemChanged()
        {
            CurrentInstanceIdx?.ChangeValueWithEffects(0);
            ReloadTree();
            OnCurrentItemChanged(CurrentSubEntity.Value);
        }

        private void ReloadTree()
        {
            CurrentTree.Value = GetTextTreeForEntity(CurrentEntity.Value);
        }
        #endregion

        #region System overrides

        private ModificationEndBarrier m_EndBarrier;

        protected override void OnCreate()
        {
            m_EndBarrier = World.GetExistingSystemManaged<ModificationEndBarrier>();
            m_nameSystem = World.GetExistingSystemManaged<NameSystem>();
            m_prefabSystem = World.GetExistingSystemManaged<PrefabSystem>();
            m_templateManager = World.GetOrCreateSystemManaged<WETemplateManager>();
            GameManager.instance.userInterface.view.Listener.BindingsReleased += () => m_initialized = false;
        }

        public override void Update()
        {
            while (m_executionQueue.TryDequeue(out var action))
            {
                action();
                InvalidateEditingSelectionIfStale();
            }
        }

        internal void ReloadTreeDelayed()
        {
            m_executionQueue.Enqueue(() => ReloadTree());
        }
        #endregion
    }
}