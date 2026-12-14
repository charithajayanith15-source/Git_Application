using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace GitAR
{
    public class GitARAppController : MonoBehaviour
    {
        [SerializeField] GitLessonCatalog catalog;
        [SerializeField] ARRaycastManager raycastManager;
        [SerializeField] Camera arCamera;
        readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
        GitARExhibit exhibit;
        Text titleText, objectiveText, lessonText, codeText, actionText, statusText;
        Button prevButton, nextButton, layerButton, moveButton;
        int lessonIndex, stepIndex;
        bool placed, quizMode, postQuiz, moveMode, draggingExhibit, draggingMouse;
        GameObject moduleTabs, lessonControls, assessmentControls;
        int questionIndex, quizScore;
        int displayedCorrectIndex;
        float pinchDistance;
        Vector2 lastTouch;
        Vector2 touchDownPosition;
        Vector2 mouseDownPosition;
        Vector3 dragPlaneOffset;
        AndroidTts tts;

        static readonly Question[] Questions =
        {
            Q(0,"Which command puts README.md in the staging area?","git add README.md","git push","git log","git init",0),
            Q(0,"What does a commit contain?","A saved snapshot and parent reference","Only a branch name","The remote URL","Unstaged files only",0),
            Q(0,"You edited two files but want one in this commit. What should you do?","Stage only the intended file","Commit everything","Delete the other file","Push first",0),
            Q(0,"What happens to the working tree after staging?","It remains editable; the staged snapshot is prepared","It becomes a remote copy","It is deleted","HEAD moves to another branch",0),
            Q(1,"What does HEAD normally identify?","The currently checked-out commit or branch","The oldest file","The remote server","The staging area",0),
            Q(1,"How are ordinary commits connected?","Each commit references its parent","Each commit replaces its parent","They have no history links","Only tags connect them",0),
            Q(1,"Which command helps inspect compact commit history?","git log --oneline","git add --oneline","git merge --oneline","git stage --log",0),
            Q(1,"Does a new commit erase its parent snapshot?","No; it adds a new snapshot to history","Yes, every time","Only after push","Only on main",0),
            Q(2,"A branch is best described as…","A movable name pointing to a commit","A full duplicate repository","A server backup","A staged file",0),
            Q(2,"Create feature/login. Which command is correct?","git branch feature/login","git commit feature/login","git remote feature/login","git add branch",0),
            Q(2,"After switching to feature/login, where does HEAD point?","At the feature branch","At every branch","At origin only","At the staging tray",0),
            Q(2,"A commit is made on feature. What normally advances?","The feature branch pointer","The main pointer too","All remote branches","No pointer",0),
            Q(3,"When might Git report a content conflict?","Both branches changed overlapping lines","A branch has a short name","A commit has a message","A file was staged",0),
            Q(3,"What should you do with conflict markers before committing?","Choose/edit the final content and remove markers","Keep markers as code","Push markers immediately","Delete both branch histories",0),
            Q(3,"After resolving app.cs, what prepares it for the merge commit?","git add app.cs","git switch app.cs","git remote app.cs","git log app.cs",0),
            Q(3,"Why does Git pause on a conflict?","It cannot infer the intended combined text","The repository is corrupt","The remote is always offline","The branch name is invalid",0),
            Q(4,"What is origin commonly used for?","A named remote repository","The first commit","The working tree","A merge conflict",0),
            Q(4,"What does git push do?","Sends local commits to a remote","Downloads a pull request only","Stages files","Rewrites every commit",0),
            Q(4,"A pull request is primarily for…","Proposing and reviewing changes before integration","Editing files in staging","Creating a local branch only","Deleting remote history",0),
            Q(4,"Which command updates remote-tracking information without merging?","git fetch","git commit","git add","git init",0),
        };

        struct Question { public int module; public string prompt; public string[] answers; public int correct; }
        static Question Q(int m, string p, string a, string b, string c, string d, int correct) => new Question { module = m, prompt = p, answers = new[] { a,b,c,d }, correct = correct };

        void Awake()
        {
            DisableTemplateObjectSpawners();
            if (!catalog) catalog = GitLessonCatalog.CreateDefault();
            if (!arCamera) arCamera = Camera.main;
            if (!raycastManager) raycastManager = FindAnyObjectByType<ARRaycastManager>();
            var templateUi = GameObject.Find("UI");
            if (templateUi) templateUi.SetActive(false);
            BuildInterface();
            ShowLesson();
#if UNITY_EDITOR
            CreateEditorExhibitPreview();
#endif
        }

        static void DisableTemplateObjectSpawners()
        {
            // The starter AR scene includes its own tap-to-spawn sample alongside this app.
            // Disable it even when Unity still has an older in-memory scene loaded.
            var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (var behaviour in behaviours)
            {
                if (!behaviour || behaviour.GetType().Name != "ObjectSpawner") continue;
                var spawner = behaviour.transform;
                behaviour.enabled = false;
                for (int i = spawner.childCount - 1; i >= 0; i--)
                    Destroy(spawner.GetChild(i).gameObject);
            }
        }

        void Update()
        {
            if (quizMode) return;
            var screen = Touchscreen.current;
            if (screen != null && screen.touches.Count > 0)
            {
                var first = screen.touches[0];
                Vector2 position = first.position.ReadValue();
                var phase = first.phase.ReadValue();
                if (phase == UnityEngine.InputSystem.TouchPhase.Began) BeginPointer(position);
                bool secondFingerDown = screen.touches.Count > 1 && screen.touches[1].press.isPressed;
                if (phase == UnityEngine.InputSystem.TouchPhase.Moved && !secondFingerDown && placed && !PointerOverUI(position)) MovePointer(position);
                if (phase == UnityEngine.InputSystem.TouchPhase.Ended)
                {
                    EndPointer(position, !secondFingerDown && Vector2.Distance(touchDownPosition, position) < 12);
                }
            }
            if (screen != null && screen.touches.Count >= 2 && screen.touches[0].press.isPressed && screen.touches[1].press.isPressed && placed)
            {
                float distance = Vector2.Distance(screen.touches[0].position.ReadValue(), screen.touches[1].position.ReadValue());
                if (pinchDistance > 0) exhibit.transform.localScale = Vector3.one * Mathf.Clamp(exhibit.transform.localScale.x * (distance / pinchDistance), .25f, 1.6f);
                pinchDistance = distance;
            }
            else pinchDistance = 0;
            if (Mouse.current != null)
            {
                Vector2 mousePosition = Mouse.current.position.ReadValue();
                if (Mouse.current.leftButton.wasPressedThisFrame && !PointerOverUI(mousePosition))
                {
                    mouseDownPosition = mousePosition; draggingMouse = true; BeginPointer(mousePosition);
                }
                if (Mouse.current.leftButton.isPressed && draggingMouse && Mouse.current.delta.ReadValue().sqrMagnitude > 0 && placed && !PointerOverUI(mousePosition))
                    MovePointer(mousePosition);
                if (Mouse.current.leftButton.wasReleasedThisFrame && draggingMouse)
                {
                    EndPointer(mousePosition, Vector2.Distance(mouseDownPosition, mousePosition) < 12);
                    draggingMouse = false;
                }
            }
        }

        void BeginPointer(Vector2 position)
        {
            lastTouch = position; touchDownPosition = position;
            draggingExhibit = placed && !PointerOverUI(position) && (moveMode || IsExhibitAt(position));
            if (draggingExhibit) CaptureDragOffset(position);
        }

        void MovePointer(Vector2 position)
        {
            if (!placed || !exhibit) return;
            float deltaX = position.x - lastTouch.x;
            if (draggingExhibit) MoveExhibitTo(position);
            else if (Mathf.Abs(deltaX) > 0.5f) exhibit.transform.Rotate(0, deltaX * .22f, 0, Space.World);
            lastTouch = position;
        }

        void EndPointer(Vector2 position, bool wasTap)
        {
            if (wasTap && !PointerOverUI(position))
            {
                if (moveMode) PlaceOrInspect(position);
                else if (IsExhibitAt(position)) HandleExhibitTap();
            }
            draggingExhibit = false;
        }

        bool IsExhibitAt(Vector2 position)
        {
            if (!arCamera || !exhibit) return false;
            var ray = arCamera.ScreenPointToRay(position);
            return Physics.Raycast(ray, out var hit, 8f) && hit.transform.IsChildOf(exhibit.transform);
        }

        void CaptureDragOffset(Vector2 position)
        {
            if (raycastManager && raycastManager.Raycast(position, hits, TrackableType.PlaneWithinPolygon))
            {
                dragPlaneOffset = exhibit.transform.position - hits[0].pose.position;
                return;
            }
#if UNITY_EDITOR
            if (arCamera)
            {
                var plane = new Plane(-arCamera.transform.forward, exhibit.transform.position);
                if (plane.Raycast(arCamera.ScreenPointToRay(position), out float distance))
                    dragPlaneOffset = exhibit.transform.position - arCamera.ScreenPointToRay(position).GetPoint(distance);
            }
#endif
        }

        void MoveExhibitTo(Vector2 position)
        {
            if (raycastManager && raycastManager.Raycast(position, hits, TrackableType.PlaneWithinPolygon))
            {
                var pose = hits[0].pose;
                exhibit.transform.SetPositionAndRotation(pose.position + dragPlaneOffset, pose.rotation);
                return;
            }
#if UNITY_EDITOR
            if (arCamera)
            {
                var ray = arCamera.ScreenPointToRay(position);
                var plane = new Plane(-arCamera.transform.forward, exhibit.transform.position);
                if (plane.Raycast(ray, out float distance)) exhibit.transform.position = ray.GetPoint(distance) + dragPlaneOffset;
            }
#endif
        }

        void HandleExhibitTap()
        {
            if (lessonIndex == 0 && stepIndex < 2) { stepIndex++; ShowLesson(); }
            else ToggleLayer();
        }

        void RequestMoveMode()
        {
            moveMode = !moveMode;
            moveButton.GetComponentInChildren<Text>().text = moveMode ? (placed ? "Cancel move" : "Cancel place") : (placed ? "Move model" : "Place model");
            statusText.text = moveMode
                ? (placed ? "Tap a new detected surface, or drag the model to reposition it." : "Move your phone to find a surface, then tap it to place the Git model.")
                : (placed ? "Model placed. Drag it to move, pinch to resize." : "Placement cancelled. Tap Place model when you are ready.");
        }

        void PlaceOrInspect(Vector2 position)
        {
            if (TryGetSurfacePose(position, out var pose))
            {
                if (placed && exhibit)
                {
                    exhibit.transform.SetPositionAndRotation(pose.position, pose.rotation);
                    moveMode = false; moveButton.GetComponentInChildren<Text>().text = "Move model";
                    statusText.text = "Model repositioned · drag it to move again, pinch to resize.";
                    return;
                }
                var root = new GameObject("Git learning exhibit"); root.transform.SetPositionAndRotation(pose.position, pose.rotation);
                root.transform.localScale = Vector3.one * .52f;
                exhibit = root.AddComponent<GitARExhibit>(); placed = true; exhibit.Build(lessonIndex, stepIndex);
                moveMode = false; moveButton.GetComponentInChildren<Text>().text = "Move model";
                statusText.text = "Exhibit placed · drag the model to move · drag empty space to rotate · pinch to resize.";
            }
            else statusText.text = "No surface found. Move slowly in good light, then tap a visible detected plane.";
        }

        bool TryGetSurfacePose(Vector2 screenPoint, out Pose pose)
        {
            if (raycastManager && raycastManager.Raycast(screenPoint, hits, TrackableType.PlaneWithinPolygon))
            {
                pose = hits[0].pose;
                return true;
            }
#if UNITY_EDITOR
            // AR planes are not available in a normal Editor Game view. Use a camera-facing
            // preview plane so a mouse click still places the exhibit at the clicked screen point.
            if (arCamera)
            {
                Vector3 normal = -arCamera.transform.forward;
                Vector3 planePoint = arCamera.transform.position + arCamera.transform.forward * 2.25f;
                var previewSurface = new Plane(normal, planePoint);
                var ray = arCamera.ScreenPointToRay(screenPoint);
                if (previewSurface.Raycast(ray, out float distance))
                {
                    Vector3 forward = Vector3.ProjectOnPlane(arCamera.transform.forward, Vector3.up).normalized;
                    if (forward.sqrMagnitude < .001f) forward = Vector3.forward;
                    pose = new Pose(ray.GetPoint(distance), Quaternion.LookRotation(forward, Vector3.up));
                    return true;
                }
            }
#endif
            pose = default;
            return false;
        }

#if UNITY_EDITOR
        void CreateEditorExhibitPreview()
        {
            if (!arCamera) return;
            arCamera.clearFlags = CameraClearFlags.SolidColor;
            arCamera.backgroundColor = new Color(.035f,.075f,.12f);
            var root = new GameObject("Git 3D Exhibit · Editor Preview");
            Vector3 forward = Vector3.ProjectOnPlane(arCamera.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            root.transform.position = arCamera.transform.position + forward * 2.25f + Vector3.up * .34f - arCamera.transform.right * (Screen.width > Screen.height ? .55f : 0f);
            root.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            root.transform.localScale = Vector3.one * .50f;
            exhibit = root.AddComponent<GitARExhibit>();
            exhibit.Build(lessonIndex, stepIndex);
            placed = true;
            if (moveButton) { moveButton.interactable = true; moveButton.GetComponentInChildren<Text>().text = "Move model"; }
            statusText.text = "3D Git exhibit preview · Android: tap Place model, then tap a detected surface.";
        }
#endif

        void ShowLesson()
        {
            var lesson = catalog.lessons[lessonIndex]; var step = lesson.steps[stepIndex];
            titleText.text = lesson.title; objectiveText.text = "OBJECTIVE  " + lesson.objective;
            lessonText.text = step.title + "\n\n" + step.explanation;
            codeText.text = "<color=#9EF4BC>▶ STEP " + (stepIndex + 1) + " CODE\n" + step.code.Replace("<", "&lt;").Replace(">", "&gt;") + "</color>";
            actionText.text = "TRY IT  " + step.action;
            prevButton.interactable = stepIndex > 0; nextButton.GetComponentInChildren<Text>().text = stepIndex == lesson.steps.Length - 1 ? "Challenge →" : "Next step →";
            if (exhibit) exhibit.Build(lessonIndex, stepIndex);
            statusText.text = placed ? "Step " + (stepIndex + 1) + " of " + lesson.steps.Length : "Tap Place model, then tap a detected floor or table surface.";
        }

        void SelectLesson(int index) { lessonIndex = index; stepIndex = 0; ShowLesson(); }
        void NextStep()
        {
            if (stepIndex + 1 < catalog.lessons[lessonIndex].steps.Length) { stepIndex++; ShowLesson(); }
            else StartChallenge();
        }
        void StartChallenge()
        {
            quizScore = 0;
            int q = System.Array.FindIndex(Questions, item => item.module == lessonIndex);
            ShowQuestion(q, false);
        }
        void ToggleLayer() { if (exhibit) exhibit.ToggleLayer(); statusText.text = "Layer changed · inspect the highlighted state."; }

        void StartQuiz(bool post)
        {
            for (int i = 0; i < answerButtons.Length; i++) { answerButtons[i].gameObject.SetActive(true); answerButtons[i].interactable = true; }
            quizMode = true; postQuiz = post; questionIndex = 0; quizScore = 0;
            ShowQuestion(post ? 10 : 0, true);
        }
        void ShowQuestion(int index, bool assessment)
        {
            questionIndex = index;
            var q = Questions[index];
            int[] order = { 0, 1, 2, 3 };
            var random = new System.Random(index * 31 + (assessment && postQuiz ? 11 : 0));
            for (int i = order.Length - 1; i > 0; i--) { int j = random.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            displayedCorrectIndex = System.Array.IndexOf(order, q.correct);
            objectiveText.text = (assessment ? (postQuiz ? "POST-QUIZ" : "PRE-QUIZ") : "MODULE CHALLENGE") + " · " + (q.module + 1);
            titleText.text = assessment ? "Knowledge check" : catalog.lessons[q.module].title;
            questionPromptText.text = q.prompt;
            feedbackText.text = "Select the best answer. Feedback appears immediately.";
            for (int i = 0; i < 4; i++) answerButtons[i].GetComponentInChildren<Text>().text = q.answers[order[i]];
            answerPanel.SetActive(true); lessonPanel.SetActive(false); statusText.text = "";
            moduleTabs.SetActive(false); lessonControls.SetActive(false); assessmentControls.SetActive(false);
            answerButtons[0].onClick.RemoveAllListeners();
            for (int i = 0; i < 4; i++) { int answer = i; answerButtons[i].onClick.RemoveAllListeners(); answerButtons[i].onClick.AddListener(() => Answer(answer, assessment)); }
        }

        void Answer(int answer, bool assessment)
        {
            var q = Questions[questionIndex]; bool correct = answer == displayedCorrectIndex;
            if (correct) quizScore++;
            feedbackText.text = (correct ? "Correct. " : "Review this idea. ") + catalog.lessons[q.module].steps[0].explanation;
            if (tts != null) tts.Speak(feedbackText.text);
            answerButtons[0].onClick.RemoveAllListeners();
            answerButtons[0].GetComponentInChildren<Text>().text = assessment ? "Continue →" : "Back to lesson";
            answerButtons[0].onClick.AddListener(() =>
            {
                if (!assessment) { quizMode = false; answerPanel.SetActive(false); lessonPanel.SetActive(true); moduleTabs.SetActive(true); lessonControls.SetActive(true); assessmentControls.SetActive(true); stepIndex = 0; ShowLesson(); return; }
                int end = postQuiz ? 20 : 10;
                if (questionIndex + 1 < end) ShowQuestion(questionIndex + 1, true);
                else FinishQuiz();
            });
            for (int i = 1; i < 4; i++) answerButtons[i].interactable = false;
            Invoke(nameof(EnableAnswers), 1.8f);
        }

        void EnableAnswers() { for (int i = 1; i < answerButtons.Length; i++) answerButtons[i].interactable = true; }
        void FinishQuiz()
        {
            PlayerPrefs.SetInt(postQuiz ? "GitAR.PostScore" : "GitAR.PreScore", quizScore); PlayerPrefs.Save();
            questionPromptText.text = (postQuiz ? "Post-quiz" : "Pre-quiz") + " complete\nScore: " + quizScore + " / 10";
            feedbackText.text = "Your progress is saved on this device. The pre and post tests use different, topic-aligned questions.";
            answerButtons[0].GetComponentInChildren<Text>().text = "Return to modules";
            answerButtons[0].onClick.RemoveAllListeners(); answerButtons[0].onClick.AddListener(() => { quizMode = false; answerPanel.SetActive(false); lessonPanel.SetActive(true); moduleTabs.SetActive(true); lessonControls.SetActive(true); assessmentControls.SetActive(true); ShowLesson(); });
            for (int i = 1; i < 4; i++) answerButtons[i].gameObject.SetActive(false);
        }

        Button[] answerButtons;
        GameObject answerPanel, lessonPanel;
        Text questionPromptText, feedbackText;
        void BuildInterface()
        {
            var canvasGo = new GameObject("Git AR Learning UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 20;
            bool landscape = Screen.width > Screen.height;
            float layoutScale = landscape ? .78f : 1f;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = landscape ? new Vector2(1920,1080) : new Vector2(1080,1920); scaler.matchWidthOrHeight = landscape ? 0f : .45f;
            if (!FindAnyObjectByType<EventSystem>())
            {
                var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            var root = Panel(canvasGo.transform, "Content", new Color(.025f,.05f,.09f,.97f)); var rootRect=root.GetComponent<RectTransform>();
            rootRect.anchorMin = landscape ? new Vector2(.54f,0) : Vector2.zero; rootRect.anchorMax = landscape ? Vector2.one : new Vector2(1,.62f);
            rootRect.offsetMin = landscape ? new Vector2(0,0) : Vector2.zero; rootRect.offsetMax = Vector2.zero;
            var column = root.AddComponent<VerticalLayoutGroup>(); column.padding = new RectOffset(22,22,18,18); column.spacing = landscape ? 8 : 11; column.childControlHeight = false; column.childControlWidth = true; column.childForceExpandHeight = false; column.childForceExpandWidth = true;
            AddText(root.transform,"GIT FIELD GUIDE  /  AR LEARNING", landscape?38:24, new Color(.45f,.93f,.76f), 46*layoutScale, FontStyle.Bold);
            AddText(root.transform,"Stay aware of your surroundings · camera remains on-device",landscape?20:14,new Color(.72f,.80f,.85f),30*layoutScale,FontStyle.Normal);
            titleText = AddText(root.transform,"", landscape?38:31,Color.white,62*layoutScale,FontStyle.Bold);
            objectiveText = AddText(root.transform,"",landscape?25:19,new Color(.62f,.82f,.96f),58*layoutScale,FontStyle.Normal);
            moduleTabs = new GameObject("Modules"); moduleTabs.transform.SetParent(root.transform,false); moduleTabs.AddComponent<LayoutElement>().preferredHeight=(landscape?92:140)*layoutScale;
            var grid = moduleTabs.AddComponent<GridLayoutGroup>(); grid.cellSize = new Vector2(landscape?142:190,landscape?52:120); grid.spacing = new Vector2(8,6); grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 5;
            string[] tabNames={"Stage","History","Branch","Merge","Remote"};
            for(int i=0;i<5;i++){int index=i; AddButton(moduleTabs.transform,tabNames[i],()=>SelectLesson(index),new Color(.11f,.19f,.29f),landscape?25:19,landscape?48:120);}
            lessonPanel = new GameObject("Lesson"); lessonPanel.transform.SetParent(root.transform,false); var lessonLayout = lessonPanel.AddComponent<VerticalLayoutGroup>(); lessonLayout.spacing=7; lessonLayout.childControlHeight=false; lessonLayout.childForceExpandHeight=false; lessonPanel.AddComponent<LayoutElement>().preferredHeight=(landscape?390:360)*layoutScale;
            lessonText = AddText(lessonPanel.transform,"",landscape?27:21,Color.white,160*layoutScale,FontStyle.Normal);
            var codePanel = Panel(lessonPanel.transform,"Highlighted Git command",new Color(.035f,.12f,.13f,.96f));
            codePanel.AddComponent<LayoutElement>().preferredHeight=100*layoutScale;
            codeText = AddText(codePanel.transform,"",landscape?26:19,new Color(.56f,.96f,.73f),100*layoutScale,FontStyle.Normal);
            Stretch(codeText.rectTransform,10,10,6,6);
            actionText = AddText(lessonPanel.transform,"",landscape?24:18,new Color(1f,.78f,.36f),74*layoutScale,FontStyle.Bold);
            answerPanel = new GameObject("Answers"); answerPanel.transform.SetParent(root.transform,false); var anslayout=answerPanel.AddComponent<VerticalLayoutGroup>(); anslayout.spacing=6; anslayout.childControlHeight=false; anslayout.childForceExpandHeight=false; answerPanel.AddComponent<LayoutElement>().preferredHeight=(landscape?445:780)*layoutScale;
            questionPromptText = AddText(answerPanel.transform,"",landscape?27:21,Color.white,82*layoutScale,FontStyle.Bold);
            feedbackText = AddText(answerPanel.transform,"",landscape?24:18,new Color(.70f,.90f,.80f),72*layoutScale,FontStyle.Normal);
            answerButtons = new Button[4]; for(int i=0;i<4;i++) answerButtons[i]=AddButton(answerPanel.transform,"Answer",null,new Color(.12f,.28f,.39f),landscape?24:18,landscape?48:144);
            answerPanel.SetActive(false);
            lessonControls = new GameObject("Lesson Controls"); lessonControls.transform.SetParent(root.transform,false); lessonControls.AddComponent<LayoutElement>().preferredHeight=(landscape?64:144)*layoutScale; var row=lessonControls.AddComponent<HorizontalLayoutGroup>(); row.spacing=8; row.childControlHeight=false; row.childForceExpandWidth=true; row.childForceExpandHeight=false;
            prevButton = AddButton(lessonControls.transform,"← Back",()=>{if(stepIndex>0){stepIndex--;ShowLesson();}},new Color(.12f,.23f,.34f),landscape?24:19,landscape?48:144);
            nextButton = AddButton(lessonControls.transform,"Next step →",NextStep,new Color(.08f,.54f,.43f),landscape?24:19,landscape?48:144);
            layerButton = AddButton(lessonControls.transform,"Toggle layer",ToggleLayer,new Color(.30f,.33f,.49f),landscape?24:19,landscape?48:144);
            assessmentControls = new GameObject("Assessments"); assessmentControls.transform.SetParent(root.transform,false); assessmentControls.AddComponent<LayoutElement>().preferredHeight=(landscape?64:144)*layoutScale; var assessRow=assessmentControls.AddComponent<HorizontalLayoutGroup>(); assessRow.spacing=8; assessRow.childControlHeight=false; assessRow.childForceExpandWidth=true;
            AddButton(assessmentControls.transform,"Pre-quiz",()=>StartQuiz(false),new Color(.13f,.30f,.48f),landscape?24:19,landscape?48:144);
            AddButton(assessmentControls.transform,"Post-quiz",()=>StartQuiz(true),new Color(.13f,.30f,.48f),landscape?24:19,landscape?48:144);
            AddButton(assessmentControls.transform,"Read aloud",()=>{if(tts!=null)tts.Speak(lessonText.text);},new Color(.30f,.26f,.43f),landscape?24:19,landscape?48:144);
            statusText = AddText(root.transform,"",landscape?20:16,new Color(.70f,.79f,.87f),50*layoutScale,FontStyle.Normal);
            tts = new AndroidTts();
            moveButton = AddButton(lessonControls.transform,"Place model",RequestMoveMode,new Color(.39f,.28f,.17f),landscape?24:19,landscape?48:144);
        }

        static GameObject Panel(Transform parent,string name,Color color){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);go.GetComponent<Image>().color=color;return go;}
        static void Stretch(RectTransform rect,float left,float right,float top,float bottom){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(left,bottom);rect.offsetMax=new Vector2(-right,-top);}
        static Text AddText(Transform parent,string value,int font,Color color,float height,FontStyle style)
        {
            var go=new GameObject("Text",typeof(RectTransform),typeof(Text),typeof(LayoutElement));go.transform.SetParent(parent,false);var t=go.GetComponent<Text>();t.text=value;t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=font;t.fontStyle=style;t.color=color;t.alignment=TextAnchor.MiddleLeft;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.resizeTextForBestFit=true;t.resizeTextMinSize=Mathf.Max(14,font-4);t.resizeTextMaxSize=font;t.supportRichText=true;go.GetComponent<LayoutElement>().preferredHeight=height;return t;
        }
        static Button AddButton(Transform parent,string label,UnityEngine.Events.UnityAction click,Color fill,int font,float height)
        {
            var go=new GameObject(label,typeof(RectTransform),typeof(Image),typeof(Button),typeof(LayoutElement));go.transform.SetParent(parent,false);go.GetComponent<Image>().color=fill;go.GetComponent<LayoutElement>().preferredHeight=height;var b=go.GetComponent<Button>();if(click!=null)b.onClick.AddListener(click);var text=AddText(go.transform,label,font,Color.white,height,FontStyle.Bold);text.alignment=TextAnchor.MiddleCenter;Stretch(text.rectTransform,8,8,0,0);return b;
        }
        static bool PointerOverUI(Vector2 position)
        {
            if(!EventSystem.current)return false;var data=new PointerEventData(EventSystem.current){position=position};var list=new List<RaycastResult>();EventSystem.current.RaycastAll(data,list);return list.Count>0;
        }
        void OnDestroy(){if(tts!=null)tts.Dispose();}

        class AndroidTts : System.IDisposable
        {
            AndroidJavaObject engine;
            public AndroidTts()
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                try { var unity= new AndroidJavaClass("com.unity3d.player.UnityPlayer");var activity=unity.GetStatic<AndroidJavaObject>("currentActivity");engine=new AndroidJavaObject("android.speech.tts.TextToSpeech",activity,new InitProxy()); }
                catch(System.Exception e){Debug.Log("Device speech is unavailable: "+e.Message);}
#endif
            }
            public void Speak(string text){if(engine==null)return;try{engine.Call<int>("speak",text,0,null,"GitAR");}catch{}}
            public void Dispose(){if(engine!=null){try{engine.Call("shutdown");engine.Dispose();}catch{}engine=null;}}
            class InitProxy:AndroidJavaProxy { public InitProxy():base("android.speech.tts.TextToSpeech$OnInitListener"){} public void onInit(int status){Debug.Log("TTS ready: "+status);} }
        }
    }
}
