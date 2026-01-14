# Simulation Unity Project

Unity-based NPC simulation with AI-powered decision making.

## Architecture

### AI Decision System
- **AI Provider**: Microsoft Phi-3 mini (4k context) via vllm on local server
- **Orchestration**: n8n workflow with LangChain integration
- **Memory**: 5-message context window for conversation continuity
- **Server**: 192.168.1.3:8000 (vllm API endpoint)

### AI Model Performance

#### ✅ GPT-4.1 Mini (Phi-3-mini-4k-instruct) - **RECOMMENDED**
- **Status**: Works excellently
- **Parameters**: 3.8B
- **Context**: 4096 tokens
- **Performance**: 
  - Fast response times (~100ms)
  - Accurate JSON formatting
  - Follows system prompts reliably
  - Good spatial reasoning
  - Natural decision-making
- **Memory**: ~2.5GB GPU (quantized)
- **Use Case**: Real-time NPC behavior, dialogue, task planning

#### ⚠️ Qwen 2.5 7B AWQ
- **Status**: Chinese language output issues
- **Not Recommended**: Outputs Chinese text despite English prompts

#### ⚠️ Mistral 7B Instruct v0.3
- **Status**: Out of memory on RTX 3060 (11.6GB)
- **Note**: Requires larger GPU or further quantization

## Components

### Core Scripts
- **NPCAgent**: Perception system with 360° vision (temporarily disabled occlusion for testing)
- **WorldController**: Target-based movement system with NavMesh pathfinding
- **AIDecisionController**: n8n communication with retry logic and JSON parsing
- **SimulationManager**: Auto-loop decision making (5-second intervals)
- **SimulationLogger**: File logging to `Application.persistentDataPath/simulation.log`

### Movement System
- **Type**: Target-based (Transform movementTarget)
- **Target Distance**: 0.2m rotation, NavMesh for movement
- **Features**: Smooth camera follow with DOTween, collision detection

### Perception
- **Vision Range**: 1000m (unlimited for testing)
- **Vision Angle**: 150°
- **Occlusion**: Disabled (Physics.Linecast commented out)
- **Format**: JSON with visible objects, distances, angles, descriptions

## Setup

### Requirements
1. Unity 2022+
2. vllm server running Phi-3 mini on 192.168.1.3:8000
3. n8n workflow active at https://n8n.acebox.eu/webhook/simulation-npc

### n8n Workflow Configuration
- **Model**: microsoft/Phi-3-mini-4k-instruct
- **Memory**: Simple Memory with 5-message context window
- **JSON Cleaning**: Custom Code node removes markdown, normalizes whitespace
- **Session**: Per-NPC session ID (10-digit random number)

### Unity Settings
- **Auto Loop**: Enabled by default (5s interval)
- **Target Movement**: Enabled
- **Manual Control**: Enabled (PlayerController)
- **Time Scale**: 1.0

## Troubleshooting

### Target Not Found Error
- **Cause**: Object IDs must match exactly (case-sensitive, with spaces)
- **Example**: LLM returns `"Work Zone"` → Unity looks for object with ID `"Work Zone"` ✅
- **Fixed**: Removed lowercase/underscore normalization in CleanIntent()

### JSON Parsing Issues
- **Solution 1**: NormalizeJson() in AIDecisionController (removes \n\r\t outside strings)
- **Solution 2**: "Clean JSON Response" Code node in n8n (removes markdown blocks)

### Vision System Debugging
- Vision occlusion temporarily disabled for testing
- View distance set to 1000m (effectively unlimited)
- Check SimulationLogger output for full perception JSON

## Logs
- **Location**: `~/Library/Application Support/DefaultCompany/SimulationTest/simulation.log` (macOS)
- **Contents**: Perception, AI requests/responses, action execution, errors
- **Format**: `[HH:mm:ss.fff] MESSAGE`

## Known Issues
1. Consecutive rotation counter increments properly (fixed double-rotation bug)
2. Target-based movement skips step_forward/step_backward actions (by design)
3. Memory window limited to 5 messages to fit Phi-3's 4k token limit

## Future Improvements
- Re-enable vision occlusion when testing complete
- Reduce vision distance to realistic value (20-30m)
- Experiment with larger context models (Mistral 7B with AWQ on larger GPU)
- Add more sophisticated NPC behaviors and needs system
