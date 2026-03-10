import re

with open('simulation.html', 'r', encoding='utf-8') as f:
    text = f.read()

# 1. ADD NEW HELPER FUNCTIONS BEFORE buildApartment

helpers = """
    // ─── WALL UTILITY WITH GAPS ───────────────────────────────────
    function wallMesh(x, y, z, w, h, d, collide = false) {
      const m = place(box(w, h, d, MAT.wall()), x, y, z);
      if (collide && w > 0.05 && d > 0.05) addWall(x, y, z, w + 0.05, h + 0.1, d + 0.05);
      return m;
    }

    function buildWallWithGap(start, end, fixedPos, axis, gapStart, gapEnd) {
      const H = 3;
      const thick = 0.12;
      const len1 = gapStart - start;
      const len2 = end - gapEnd;

      if (len1 > 0) {
        if (axis === 'X') wallMesh(start + len1/2, H/2, fixedPos, len1, H, thick, true);
        else wallMesh(fixedPos, H/2, start + len1/2, thick, H, len1, true);
      }
      if (len2 > 0) {
        if (axis === 'X') wallMesh(gapEnd + len2/2, H/2, fixedPos, len2, H, thick, true);
        else wallMesh(fixedPos, H/2, gapEnd + len2/2, thick, H, len2, true);
      }

      // Lintel
      const lintelH = 3.0 - 2.1;
      const lintelY = 2.1 + lintelH/2;
      const gapLen = gapEnd - gapStart;
      if (axis === 'X') wallMesh((gapStart+gapEnd)/2, lintelY, fixedPos, gapLen, lintelH, thick, true);
      else wallMesh(fixedPos, lintelY, (gapStart+gapEnd)/2, thick, lintelH, gapLen, true);
    }

    function buildRoomWalls(minX, maxX, minZ, maxZ, doorWall /* 'N', 'S', 'E', 'W' */, doorCenter, doorWidth) {
      const H = 3;
      const thick = 0.12;
      const cy = H / 2;

      // N: minZ
      if (doorWall === 'N') buildWallWithGap(minX, maxX, minZ, 'X', doorCenter - doorWidth/2, doorCenter + doorWidth/2);
      else wallMesh((minX+maxX)/2, cy, minZ, Math.abs(maxX-minX)+thick, H, thick, true);

      // S: maxZ
      if (doorWall === 'S') buildWallWithGap(minX, maxX, maxZ, 'X', doorCenter - doorWidth/2, doorCenter + doorWidth/2);
      else wallMesh((minX+maxX)/2, cy, maxZ, Math.abs(maxX-minX)+thick, H, thick, true);

      // W: minX
      if (doorWall === 'W') buildWallWithGap(minZ, maxZ, minX, 'Z', doorCenter - doorWidth/2, doorCenter + doorWidth/2);
      else wallMesh(minX, cy, (minZ+maxZ)/2, thick, H, Math.abs(maxZ-minZ)+thick, true);

      // E: maxX
      if (doorWall === 'E') buildWallWithGap(minZ, maxZ, maxX, 'Z', doorCenter - doorWidth/2, doorCenter + doorWidth/2);
      else wallMesh(maxX, cy, (minZ+maxZ)/2, thick, H, Math.abs(maxZ-minZ)+thick, true);
    }
"""

text = re.sub(r'(\s*// ─── WALL UTILITY ────────────────────────────────────────────\s+function wallMesh\([^}]+\}\s+)', r'\n' + helpers + '\n', text)
if helpers not in text:
    print("Could not insert wall utility.")
    
# Remove the old wallMesh
old_wall = "function wallMesh(x, y, z, w, h, d, collide = false) {\n      const m = place(box(w, h, d, MAT.wall()), x, y, z);\n      if (collide && w > 0.05) addWall(x, y, z, w + 0.05, h + 0.1, d + 0.05);\n      return m;\n    }"
if old_wall in text:
    text = text.replace(old_wall, "")

# REWRITE DOOR CLASS
door_code = """
    class Door {
      constructor(x, y, z, roomName, rotation, openSwing) {
        this.isOpen = false;
        this.isAnimating = false;
        this.roomName = roomName;
        this.baseRotation = rotation;
        this.openAngle = rotation + openSwing;

        this.pivot = new THREE.Object3D();
        this.pivot.position.set(x, y, z);
        this.pivot.rotation.y = rotation;
        scene.add(this.pivot);

        const doorWidth = 0.9;
        const doorMesh = new THREE.Mesh(new THREE.BoxGeometry(doorWidth, 2.1, 0.06), MAT.door());
        doorMesh.castShadow = true;
        doorMesh.position.set(doorWidth / 2, 1.05, 0); 
        this.pivot.add(doorMesh);

        this.buildFrame(x, y, z, doorWidth, rotation);

        this.bbox = new THREE.Box3();
        this.updateBBox();

        this.prompt = `Open ${roomName} Door`;
        interactables.push(this);
      }

      buildFrame(x, y, z, w, rot) {
         const fm = mat(0x5a3e20, 0.4);
         const frameGrp = new THREE.Object3D();
         frameGrp.position.set(x, y, z);
         frameGrp.rotation.y = rot;
         scene.add(frameGrp);

         const p1 = new THREE.Mesh(new THREE.BoxGeometry(0.08, 2.2, 0.12), fm);
         p1.position.set(0, 1.1, 0);
         frameGrp.add(p1);

         const p2 = new THREE.Mesh(new THREE.BoxGeometry(0.08, 2.2, 0.12), fm);
         p2.position.set(w, 1.1, 0);
         frameGrp.add(p2);

         const t1 = new THREE.Mesh(new THREE.BoxGeometry(w + 0.08, 0.1, 0.12), fm);
         t1.position.set(w/2, 2.15, 0);
         frameGrp.add(t1);
      }

      updateBBox() {
        const doorChild = this.pivot.children[0];
        const worldPos = new THREE.Vector3();
        doorChild.getWorldPosition(worldPos);
        this.bbox.setFromCenterAndSize(worldPos, new THREE.Vector3(1.2, 2.4, 0.5));
      }

      getPrompt() {
        return this.isOpen ? `Close ${this.roomName} Door` : `Open ${this.roomName} Door`;
      }

      interact() {
        if (this.isAnimating) return;
        this.isOpen = !this.isOpen;
        this.animateTo(this.isOpen ? this.openAngle : this.baseRotation);
      }

      animateTo(targetY) {
        this.isAnimating = true;
        this._targetY = targetY;
      }

      update(dt) {
        if (!this.isAnimating) return;
        const cur = this.pivot.rotation.y;
        const diff = this._targetY - cur;
        if (Math.abs(diff) < 0.005) {
          this.pivot.rotation.y = this._targetY;
          this.isAnimating = false;
        } else {
          this.pivot.rotation.y += diff * Math.min(dt * 4, 1);
        }
        this.updateBBox();
      }
    }

    function makeDoor(x, y, z, roomName, hingeDir) {
      return new Door(x, y, z, roomName, hingeDir);
    }
"""

text = re.sub(r'(\s*class Door \{.*?function makeDoor\([^}]+\}\s+)\n', r'\n' + door_code.replace('\\', '\\\\') + '\n', text, flags=re.DOTALL)


# REWRITE BUILD FUNCTIONS
# Hallway 
old_hall = re.search(r'function buildHallway\(\) \{.*?(?=function buildLivingRoom\(\) \{)', text, re.DOTALL).group(0)
new_hall = """function buildHallway() {
      const H = 3;
      place(box(2.4, 0.1, 12, MAT.floor()), 0, 0.05, 0);
      place(box(2.4, 0.1, 12, MAT.ceiling()), 0, H + 0.05, 0);
      
      // End walls
      wallMesh(0, H / 2, 6.1, 2.5, H, thick=0.12, true);
      wallMesh(0, H / 2, -6.1, 2.5, H, thick=0.12, true);
      
      // Remainder walls that rooms don't cover (rooms cover -6 to 5.5)
      wallMesh(-1.2, H / 2, 5.75, 0.12, H, 0.5, true); 
      wallMesh(1.2, H / 2, 5.75, 0.12, H, 0.5, true); 

      const hl = addPointLight(0, 2.6, 0, 0xfff8e0, 1.5, 6, 'hallway');
      roomLights['Hallway'] = [hl];
      roomZones.push({ minX: -1.2, maxX: 1.2, minZ: -6, maxZ: 6, name: 'Hallway' });
    }
"""
text = text.replace(old_hall, new_hall)


# Living Room
old_living = re.search(r'function buildLivingRoom\(\) \{.*?(?=function buildBedroom\(\) \{)', text, re.DOTALL).group(0)
new_living = """function buildLivingRoom() {
      const W = 8, D = 6, H = 3;
      const minX = -9.2, maxX = -1.2;
      const minZ = -0.5, maxZ = 5.5;

      place(box(W, 0.1, D, MAT.carpet()), (minX+maxX)/2, 0.05, (minZ+maxZ)/2);
      place(box(W + 0.2, 0.1, D + 0.2, MAT.ceiling()), (minX+maxX)/2, H + 0.05, (minZ+maxZ)/2);

      const doorCenterZ = 1.7; // 1.25 to 2.15
      buildRoomWalls(minX, maxX, minZ, maxZ, 'E', doorCenterZ, 0.9);

      const ox = (minX+maxX)/2, oz = (minZ+maxZ)/2;
      
      makeSofa(ox - 2, 0.4, oz + 2);
      makeTVStand(ox - 3.2, 0, oz - 2);
      makeCoffeeTable(ox - 1, 0, oz + 0.5);
      makeBookshelf(ox - 3.7, 0, oz + 2.5);
      makeRug(ox - 1, 0.12, oz + 0.5, 4, 2.5);

      // East wall door: Wall spans Z axis. Initial rotation Math.PI/2 (opening to hallway)
      const doorWall = 'E'; // E means +X normal
      new Door(maxX + 0.06, 0, doorCenterZ - 0.45, 'Living Room', -Math.PI/2, Math.PI/2);
      
      const ll = addPointLight(ox, 2.6, oz, 0xfff5d0, 2, 9, 'living');
      roomLights['Living Room'] = [ll];
      roomZones.push({ minX, maxX, minZ, maxZ, name: 'Living Room' });
    }
"""
text = text.replace(old_living, new_living)


# Bedroom
old_bed = re.search(r'function buildBedroom\(\) \{.*?(?=function buildKitchen\(\) \{)', text, re.DOTALL).group(0)
new_bed = """function buildBedroom() {
      const W = 5, D = 6.5, H = 3;
      const minX = 1.2, maxX = 6.2;
      const minZ = -1.0, maxZ = 5.5;
      const ox = (minX+maxX)/2, oz = (minZ+maxZ)/2;

      place(box(W, 0.1, D, mat(0x9a8070, 0.6)), ox, 0.05, oz);
      place(box(W, 0.1, D, MAT.ceiling()), ox, H + 0.05, oz);

      const doorCenterZ = 2.5; 
      buildRoomWalls(minX, maxX, minZ, maxZ, 'W', doorCenterZ, 0.9);

      makeBed(ox + 1, 0, oz + 1.2);
      makeWardrobe(ox + 1.8, 0, oz - 1.8);
      makeDesk(ox - 1.2, 0, oz - 1.8);
      makeNightstand(ox - 0.3, 0, oz + 1.8);

      // West wall door: Wall spans Z axis. 
      new Door(minX - 0.06, 0, doorCenterZ + 0.45, 'Bedroom', Math.PI/2, -Math.PI/2);

      const bl = addPointLight(ox, 2.6, oz, 0xfff0d0, 1.8, 7, 'bedroom');
      roomLights['Bedroom'] = [bl];
      roomZones.push({ minX, maxX, minZ, maxZ, name: 'Bedroom' });
    }
"""
text = text.replace(old_bed, new_bed)


# Kitchen
old_kitch = re.search(r'function buildKitchen\(\) \{.*?(?=function buildBathroom\(\) \{)', text, re.DOTALL).group(0)
new_kitch = """function buildKitchen() {
      const W = 5, D = 5.5, H = 3;
      const minX = -6.2, maxX = -1.2;
      const minZ = -6.0, maxZ = -0.5;
      const ox = (minX+maxX)/2, oz = (minZ+maxZ)/2;

      place(box(W, 0.1, D, MAT.floor()), ox, 0.05, oz);
      place(box(W, 0.1, D, MAT.ceiling()), ox, H + 0.05, oz);

      const doorCenterZ = -3.2; 
      buildRoomWalls(minX, maxX, minZ, maxZ, 'E', doorCenterZ, 0.9);

      makeKitchenCounters(ox, oz);
      new Door(maxX + 0.06, 0, doorCenterZ - 0.45, 'Kitchen', -Math.PI/2, Math.PI/2);

      const kl = addSpotLight(ox, 2.8, oz, 0xfff8f0, 3, 8, 'kitchen');
      roomLights['Kitchen'] = [kl];
      roomZones.push({ minX, maxX, minZ, maxZ, name: 'Kitchen' });
    }
"""
text = text.replace(old_kitch, new_kitch)


# Bathroom
old_bath = re.search(r'function buildBathroom\(\) \{.*?(?=function wallMesh)', text, re.DOTALL).group(0)
new_bath = """function buildBathroom() {
      const W = 4, D = 5, H = 3;
      const minX = 1.2, maxX = 5.2;
      const minZ = -6.0, maxZ = -1.0;
      const ox = (minX+maxX)/2, oz = (minZ+maxZ)/2;

      place(box(W, 0.1, D, MAT.bathroom()), ox, 0.05, oz);
      place(box(W, 0.1, D, MAT.ceiling()), ox, H + 0.05, oz);

      const doorCenterZ = -3.8;
      buildRoomWalls(minX, maxX, minZ, maxZ, 'W', doorCenterZ, 0.9);

      makeBathroomFixtures(ox, oz);
      new Door(minX - 0.06, 0, doorCenterZ + 0.45, 'Bathroom', Math.PI/2, -Math.PI/2);

      const btl = addSpotLight(ox, 2.8, oz, 0xe8f0ff, 2, 6, 'bathroom');
      roomLights['Bathroom'] = [btl];
      roomZones.push({ minX, maxX, minZ, maxZ, name: 'Bathroom' });
    }
"""
text = text.replace(old_bath, new_bath)

with open('simulation.html', 'w', encoding='utf-8') as f:
    f.write(text)

print("Updated simulation.html layout logic!")
