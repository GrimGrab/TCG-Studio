export namespace art {
	
	export class DisplayFaces {
	    front: number[];
	    lid: number[];
	    confident: boolean;
	
	    static createFrom(source: any = {}) {
	        return new DisplayFaces(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.front = source["front"];
	        this.lid = source["lid"];
	        this.confident = source["confident"];
	    }
	}

}

export namespace cardshader {
	
	export class StarterParam {
	    name: string;
	    kind: string;
	    value?: number[];
	    min?: number;
	    max?: number;
	
	    static createFrom(source: any = {}) {
	        return new StarterParam(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.kind = source["kind"];
	        this.value = source["value"];
	        this.min = source["min"];
	        this.max = source["max"];
	    }
	}
	export class Starter {
	    name: string;
	    about: string;
	    code: string;
	    params: StarterParam[];
	    draws?: string;
	    mix?: string;
	    mixStrength?: number;
	
	    static createFrom(source: any = {}) {
	        return new Starter(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.about = source["about"];
	        this.code = source["code"];
	        this.params = this.convertValues(source["params"], StarterParam);
	        this.draws = source["draws"];
	        this.mix = source["mix"];
	        this.mixStrength = source["mixStrength"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	export class StockShader {
	    id: string;
	    name: string;
	    border: string;
	    code: string;
	    params: StarterParam[];
	    bundle: string;
	
	    static createFrom(source: any = {}) {
	        return new StockShader(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.border = source["border"];
	        this.code = source["code"];
	        this.params = this.convertValues(source["params"], StarterParam);
	        this.bundle = source["bundle"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class TutorialStep {
	    title: string;
	    why: string;
	    try?: string;
	    add?: string;
	    where?: string;
	    code: string;
	    params?: StarterParam[];
	    draws?: string;
	    uses: string;
	
	    static createFrom(source: any = {}) {
	        return new TutorialStep(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.title = source["title"];
	        this.why = source["why"];
	        this.try = source["try"];
	        this.add = source["add"];
	        this.where = source["where"];
	        this.code = source["code"];
	        this.params = this.convertValues(source["params"], StarterParam);
	        this.draws = source["draws"];
	        this.uses = source["uses"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class Wrapping {
	    head: string;
	    tail: string;
	    bridge: string;
	
	    static createFrom(source: any = {}) {
	        return new Wrapping(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.head = source["head"];
	        this.tail = source["tail"];
	        this.bridge = source["bridge"];
	    }
	}

}

export namespace catalog {
	
	export class AddResult {
	    added: string[];
	    skipped: string[];
	
	    static createFrom(source: any = {}) {
	        return new AddResult(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.added = source["added"];
	        this.skipped = source["skipped"];
	    }
	}
	export class Deleted {
	    setups: string[];
	    setIds: string[];
	    removed: number;
	
	    static createFrom(source: any = {}) {
	        return new Deleted(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.setups = source["setups"];
	        this.setIds = source["setIds"];
	        this.removed = source["removed"];
	    }
	}
	export class SetupRef {
	    id: string;
	    name: string;
	
	    static createFrom(source: any = {}) {
	        return new SetupRef(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	    }
	}
	export class Entry {
	    kind: string;
	    key: string;
	    id: string;
	    name: string;
	    sub: string;
	    detail: string;
	    origin: string;
	    originKind: string;
	    author: string;
	    source: string;
	    converted: boolean;
	    saved: boolean;
	    from: string;
	    here: boolean;
	    usedBy: SetupRef[];
	    cover: string;
	    icon: string;
	    base: string;
	    look?: content.Look;
	
	    static createFrom(source: any = {}) {
	        return new Entry(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.key = source["key"];
	        this.id = source["id"];
	        this.name = source["name"];
	        this.sub = source["sub"];
	        this.detail = source["detail"];
	        this.origin = source["origin"];
	        this.originKind = source["originKind"];
	        this.author = source["author"];
	        this.source = source["source"];
	        this.converted = source["converted"];
	        this.saved = source["saved"];
	        this.from = source["from"];
	        this.here = source["here"];
	        this.usedBy = this.convertValues(source["usedBy"], SetupRef);
	        this.cover = source["cover"];
	        this.icon = source["icon"];
	        this.base = source["base"];
	        this.look = this.convertValues(source["look"], content.Look);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}

}

export namespace content {
	
	export class Kind {
	    id: string;
	    one: string;
	    many: string;
	    title: string;
	
	    static createFrom(source: any = {}) {
	        return new Kind(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.one = source["one"];
	        this.many = source["many"];
	        this.title = source["title"];
	    }
	}
	export class Look {
	    model: number;
	    female?: boolean;
	    tint?: string;
	    print?: string;
	    animation?: boolean;
	
	    static createFrom(source: any = {}) {
	        return new Look(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.model = source["model"];
	        this.female = source["female"];
	        this.tint = source["tint"];
	        this.print = source["print"];
	        this.animation = source["animation"];
	    }
	}

}

export namespace customers {
	
	export class Perk {
	    id: string;
	    name: string;
	    description: string;
	    opposite?: string;
	    effects: Record<string, number>;
	    lines?: Record<string, Array<string>>;
	
	    static createFrom(source: any = {}) {
	        return new Perk(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.description = source["description"];
	        this.opposite = source["opposite"];
	        this.effects = source["effects"];
	        this.lines = source["lines"];
	    }
	}
	export class Situation {
	    id: string;
	    mood?: string;
	    label: string;
	
	    static createFrom(source: any = {}) {
	        return new Situation(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.mood = source["mood"];
	        this.label = source["label"];
	    }
	}
	export class Trait {
	    id: string;
	    name: string;
	    description: string;
	    opposite?: string;
	    requires?: string;
	    weight?: number;
	    effects: Record<string, number>;
	    lines: Record<string, Array<string>>;
	
	    static createFrom(source: any = {}) {
	        return new Trait(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.description = source["description"];
	        this.opposite = source["opposite"];
	        this.requires = source["requires"];
	        this.weight = source["weight"];
	        this.effects = source["effects"];
	        this.lines = source["lines"];
	    }
	}
	export class NickDeed {
	    id: string;
	    label: string;
	    words: string[];
	
	    static createFrom(source: any = {}) {
	        return new NickDeed(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.label = source["label"];
	        this.words = source["words"];
	    }
	}
	export class Defaults {
	    nicknames: NickDeed[];
	    names: Record<string, Array<string>>;
	    base: Record<string, number>;
	    traits: Trait[];
	    situations: Situation[];
	    lines: Record<string, Array<string>>;
	    employeePerks: Perk[];
	    employeeSituations: Situation[];
	    employeeLines: Record<string, Array<string>>;
	
	    static createFrom(source: any = {}) {
	        return new Defaults(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.nicknames = this.convertValues(source["nicknames"], NickDeed);
	        this.names = source["names"];
	        this.base = source["base"];
	        this.traits = this.convertValues(source["traits"], Trait);
	        this.situations = this.convertValues(source["situations"], Situation);
	        this.lines = source["lines"];
	        this.employeePerks = this.convertValues(source["employeePerks"], Perk);
	        this.employeeSituations = this.convertValues(source["employeeSituations"], Situation);
	        this.employeeLines = source["employeeLines"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	
	export class Saved {
	    id: string;
	    name: string;
	    female?: boolean;
	    model: number;
	    traits: string[];
	    skill: number;
	    lines?: Record<string, Array<string>>;
	    removed?: Record<string, Array<string>>;
	    nickname?: string;
	    anims?: Record<string, Array<string>>;
	    animsOff?: Record<string, Array<string>>;
	    outfit?: setfmt.OutfitSlot[];
	    face?: setfmt.CustomerFace;
	    portrait?: string;
	    voice?: setfmt.CustomerVoice;
	    faceId?: string;
	    visits: number;
	    spent: number;
	    lastDay: number;
	    origin: string;
	    slot: string;
	
	    static createFrom(source: any = {}) {
	        return new Saved(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.female = source["female"];
	        this.model = source["model"];
	        this.traits = source["traits"];
	        this.skill = source["skill"];
	        this.lines = source["lines"];
	        this.removed = source["removed"];
	        this.nickname = source["nickname"];
	        this.anims = source["anims"];
	        this.animsOff = source["animsOff"];
	        this.outfit = this.convertValues(source["outfit"], setfmt.OutfitSlot);
	        this.face = this.convertValues(source["face"], setfmt.CustomerFace);
	        this.portrait = source["portrait"];
	        this.voice = this.convertValues(source["voice"], setfmt.CustomerVoice);
	        this.faceId = source["faceId"];
	        this.visits = source["visits"];
	        this.spent = source["spent"];
	        this.lastDay = source["lastDay"];
	        this.origin = source["origin"];
	        this.slot = source["slot"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class SetupLines {
	    lines: Record<string, Array<string>>;
	    removed?: Record<string, Array<string>>;
	    names?: Record<string, Array<string>>;
	    namesOff?: Record<string, Array<string>>;
	    employeeLines?: Record<string, Array<string>>;
	    employeeRemoved?: Record<string, Array<string>>;
	
	    static createFrom(source: any = {}) {
	        return new SetupLines(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.lines = source["lines"];
	        this.removed = source["removed"];
	        this.names = source["names"];
	        this.namesOff = source["namesOff"];
	        this.employeeLines = source["employeeLines"];
	        this.employeeRemoved = source["employeeRemoved"];
	    }
	}
	

}

export namespace debuglog {
	
	export class Note {
	    level: string;
	    text: string;
	
	    static createFrom(source: any = {}) {
	        return new Note(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.level = source["level"];
	        this.text = source["text"];
	    }
	}
	export class Report {
	    path: string;
	    found: boolean;
	    when: string;
	    size: number;
	    truncated: boolean;
	    bepinex: string;
	    loadedVersion: string;
	    errors: number;
	    notes: Note[];
	    header: string;
	    log: string;
	
	    static createFrom(source: any = {}) {
	        return new Report(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.path = source["path"];
	        this.found = source["found"];
	        this.when = source["when"];
	        this.size = source["size"];
	        this.truncated = source["truncated"];
	        this.bepinex = source["bepinex"];
	        this.loadedVersion = source["loadedVersion"];
	        this.errors = source["errors"];
	        this.notes = this.convertValues(source["notes"], Note);
	        this.header = source["header"];
	        this.log = source["log"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}

}

export namespace decoart {
	
	export class Poster {
	    width: number;
	    frame: number;
	    color: string;
	    depth: number;
	
	    static createFrom(source: any = {}) {
	        return new Poster(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.width = source["width"];
	        this.frame = source["frame"];
	        this.color = source["color"];
	        this.depth = source["depth"];
	    }
	}

}

export namespace epl {
	
	export class Tier {
	    name: string;
	    cards: number;
	    perPack: number;
	    perCard: number;
	    rarity: string;
	
	    static createFrom(source: any = {}) {
	        return new Tier(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.cards = source["cards"];
	        this.perPack = source["perPack"];
	        this.perCard = source["perCard"];
	        this.rarity = source["rarity"];
	    }
	}

}

export namespace figurine {
	
	export class Placement {
	    rotX: number;
	    rotY: number;
	    rotZ: number;
	    height: number;
	    anchor: number[];
	
	    static createFrom(source: any = {}) {
	        return new Placement(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.rotX = source["rotX"];
	        this.rotY = source["rotY"];
	        this.rotZ = source["rotZ"];
	        this.height = source["height"];
	        this.anchor = source["anchor"];
	    }
	}

}

export namespace forge {
	
	export class Status {
	    dir: string;
	    installed: boolean;
	    forgeVersion: string;
	    javaVersion: string;
	    outdated: boolean;
	    pinned: string;
	    sizeMB: number;
	
	    static createFrom(source: any = {}) {
	        return new Status(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.dir = source["dir"];
	        this.installed = source["installed"];
	        this.forgeVersion = source["forgeVersion"];
	        this.javaVersion = source["javaVersion"];
	        this.outdated = source["outdated"];
	        this.pinned = source["pinned"];
	        this.sizeMB = source["sizeMB"];
	    }
	}

}

export namespace game {
	
	export class Status {
	    gameDir: string;
	    found: boolean;
	    bepInEx: boolean;
	    modInstalled: boolean;
	    templatesFound: boolean;
	
	    static createFrom(source: any = {}) {
	        return new Status(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.gameDir = source["gameDir"];
	        this.found = source["found"];
	        this.bepInEx = source["bepInEx"];
	        this.modInstalled = source["modInstalled"];
	        this.templatesFound = source["templatesFound"];
	    }
	}

}

export namespace gameextract {
	
	export class CardFrame {
	    template: string;
	    border: string;
	    file: string;
	
	    static createFrom(source: any = {}) {
	        return new CardFrame(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.template = source["template"];
	        this.border = source["border"];
	        this.file = source["file"];
	    }
	}
	export class EditionLabel {
	    cardWidth: number;
	    cardHeight: number;
	    cardX: number;
	    offsetWidth: number;
	    offsetHeight: number;
	    x: number;
	    y: number;
	    w: number;
	    h: number;
	    fontSize: number;
	    autoSize: boolean;
	    sizeMin: number;
	    sizeMax: number;
	    color: number[];
	    font: unityfs.TMPFont;
	    atlas: string;
	
	    static createFrom(source: any = {}) {
	        return new EditionLabel(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.cardWidth = source["cardWidth"];
	        this.cardHeight = source["cardHeight"];
	        this.cardX = source["cardX"];
	        this.offsetWidth = source["offsetWidth"];
	        this.offsetHeight = source["offsetHeight"];
	        this.x = source["x"];
	        this.y = source["y"];
	        this.w = source["w"];
	        this.h = source["h"];
	        this.fontSize = source["fontSize"];
	        this.autoSize = source["autoSize"];
	        this.sizeMin = source["sizeMin"];
	        this.sizeMax = source["sizeMax"];
	        this.color = source["color"];
	        this.font = this.convertValues(source["font"], unityfs.TMPFont);
	        this.atlas = source["atlas"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}

}

export namespace gamify {
	
	export class AccessoryPreview {
	    id: string;
	    name: string;
	    kind: string;
	    before: setfmt.AccessoryLicense;
	    after: setfmt.AccessoryLicense;
	    hasBig: boolean;
	
	    static createFrom(source: any = {}) {
	        return new AccessoryPreview(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.kind = source["kind"];
	        this.before = this.convertValues(source["before"], setfmt.AccessoryLicense);
	        this.after = this.convertValues(source["after"], setfmt.AccessoryLicense);
	        this.hasBig = source["hasBig"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class TopCard {
	    name: string;
	    rarity: string;
	    before: number;
	    after: number;
	
	    static createFrom(source: any = {}) {
	        return new TopCard(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.rarity = source["rarity"];
	        this.before = source["before"];
	        this.after = source["after"];
	    }
	}
	export class Preview {
	    id: string;
	    name: string;
	    tier: number;
	    license: setfmt.License;
	    packCost: number;
	    like: string;
	    installed: boolean;
	    avgBefore: Record<string, number>;
	    avgAfter: Record<string, number>;
	    top: TopCard[];
	    locked: number;
	
	    static createFrom(source: any = {}) {
	        return new Preview(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.tier = source["tier"];
	        this.license = this.convertValues(source["license"], setfmt.License);
	        this.packCost = source["packCost"];
	        this.like = source["like"];
	        this.installed = source["installed"];
	        this.avgBefore = source["avgBefore"];
	        this.avgAfter = source["avgAfter"];
	        this.top = this.convertValues(source["top"], TopCard);
	        this.locked = source["locked"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class Settings {
	    mode: string;
	    borderCurve: string;
	    tierStep: number;
	    packCostScale: number;
	    progression: boolean;
	    maxLevel: number;
	
	    static createFrom(source: any = {}) {
	        return new Settings(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.mode = source["mode"];
	        this.borderCurve = source["borderCurve"];
	        this.tierStep = source["tierStep"];
	        this.packCostScale = source["packCostScale"];
	        this.progression = source["progression"];
	        this.maxLevel = source["maxLevel"];
	    }
	}

}

export namespace importer {
	
	export class Booster {
	    game: string;
	    name: string;
	    slots: setfmt.Slot[];
	    foilChance: number;
	    estimate: boolean;
	
	    static createFrom(source: any = {}) {
	        return new Booster(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.game = source["game"];
	        this.name = source["name"];
	        this.slots = this.convertValues(source["slots"], setfmt.Slot);
	        this.foilChance = source["foilChance"];
	        this.estimate = source["estimate"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class EPLItem {
	    key: string;
	    id: string;
	    name: string;
	    kind: string;
	    base: string;
	    exists: boolean;
	    note?: string;
	
	    static createFrom(source: any = {}) {
	        return new EPLItem(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.key = source["key"];
	        this.id = source["id"];
	        this.name = source["name"];
	        this.kind = source["kind"];
	        this.base = source["base"];
	        this.exists = source["exists"];
	        this.note = source["note"];
	    }
	}
	export class EPLPack {
	    name: string;
	    box: string;
	    strategy: string;
	    foilChance: number;
	
	    static createFrom(source: any = {}) {
	        return new EPLPack(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.box = source["box"];
	        this.strategy = source["strategy"];
	        this.foilChance = source["foilChance"];
	    }
	}
	export class EPLSkipped {
	    name: string;
	    kind: string;
	    reason: string;
	
	    static createFrom(source: any = {}) {
	        return new EPLSkipped(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.kind = source["kind"];
	        this.reason = source["reason"];
	    }
	}
	export class EPLSet {
	    code: string;
	    projectId: string;
	    imported: boolean;
	    name: string;
	    cards: number;
	    tiers: epl.Tier[];
	    packs: EPLPack[];
	    renderMode: string;
	    problems: string[];
	    problemCount: number;
	    warnings: string[];
	
	    static createFrom(source: any = {}) {
	        return new EPLSet(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.code = source["code"];
	        this.projectId = source["projectId"];
	        this.imported = source["imported"];
	        this.name = source["name"];
	        this.cards = source["cards"];
	        this.tiers = this.convertValues(source["tiers"], epl.Tier);
	        this.packs = this.convertValues(source["packs"], EPLPack);
	        this.renderMode = source["renderMode"];
	        this.problems = source["problems"];
	        this.problemCount = source["problemCount"];
	        this.warnings = source["warnings"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class EPLPreview {
	    mod: string;
	    name: string;
	    modName: string;
	    sets: EPLSet[];
	    items: EPLItem[];
	    skipped: EPLSkipped[];
	    warnings: string[];
	
	    static createFrom(source: any = {}) {
	        return new EPLPreview(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.mod = source["mod"];
	        this.name = source["name"];
	        this.modName = source["modName"];
	        this.sets = this.convertValues(source["sets"], EPLSet);
	        this.items = this.convertValues(source["items"], EPLItem);
	        this.skipped = this.convertValues(source["skipped"], EPLSkipped);
	        this.warnings = source["warnings"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	
	export class Facet {
	    value: string;
	    label: string;
	
	    static createFrom(source: any = {}) {
	        return new Facet(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.value = source["value"];
	        this.label = source["label"];
	    }
	}
	export class FolderSample {
	    file: string;
	    number: string;
	    name: string;
	
	    static createFrom(source: any = {}) {
	        return new FolderSample(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.file = source["file"];
	        this.number = source["number"];
	        this.name = source["name"];
	    }
	}
	export class RarityCount {
	    name: string;
	    game: string;
	    cards: number;
	
	    static createFrom(source: any = {}) {
	        return new RarityCount(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.game = source["game"];
	        this.cards = source["cards"];
	    }
	}
	export class FolderPreview {
	    dir: string;
	    name: string;
	    projectId: string;
	    imported: boolean;
	    cards: number;
	    rarities: RarityCount[];
	    csv: boolean;
	    csvRows: number;
	    csvMatched: number;
	    unmatched: string[];
	    skipped: string[];
	    logo: boolean;
	    rotated: number;
	    offShape: number;
	    warnings: string[];
	    samples: FolderSample[];
	    versionCards: number;
	    versionPictures: number;
	
	    static createFrom(source: any = {}) {
	        return new FolderPreview(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.dir = source["dir"];
	        this.name = source["name"];
	        this.projectId = source["projectId"];
	        this.imported = source["imported"];
	        this.cards = source["cards"];
	        this.rarities = this.convertValues(source["rarities"], RarityCount);
	        this.csv = source["csv"];
	        this.csvRows = source["csvRows"];
	        this.csvMatched = source["csvMatched"];
	        this.unmatched = source["unmatched"];
	        this.skipped = source["skipped"];
	        this.logo = source["logo"];
	        this.rotated = source["rotated"];
	        this.offShape = source["offShape"];
	        this.warnings = source["warnings"];
	        this.samples = this.convertValues(source["samples"], FolderSample);
	        this.versionCards = source["versionCards"];
	        this.versionPictures = source["versionPictures"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	export class IconJob {
	    id: string;
	    kind: string;
	    base: string;
	    texture: string;
	
	    static createFrom(source: any = {}) {
	        return new IconJob(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.kind = source["kind"];
	        this.base = source["base"];
	        this.texture = source["texture"];
	    }
	}
	export class Options {
	    includeVariants: boolean;
	    imageWidth: number;
	    rarityMap: Record<string, string>;
	    lang?: string;
	    imageFormat?: string;
	    useLibrary?: boolean;
	    setName?: string;
	    stripNumbers?: boolean;
	    keepRarities?: boolean;
	    originMod?: string;
	    originAuthor?: string;
	    originLink?: string;
	
	    static createFrom(source: any = {}) {
	        return new Options(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.includeVariants = source["includeVariants"];
	        this.imageWidth = source["imageWidth"];
	        this.rarityMap = source["rarityMap"];
	        this.lang = source["lang"];
	        this.imageFormat = source["imageFormat"];
	        this.useLibrary = source["useLibrary"];
	        this.setName = source["setName"];
	        this.stripNumbers = source["stripNumbers"];
	        this.keepRarities = source["keepRarities"];
	        this.originMod = source["originMod"];
	        this.originAuthor = source["originAuthor"];
	        this.originLink = source["originLink"];
	    }
	}
	export class PreviewCard {
	    name: string;
	    number: string;
	    rarity: string;
	    game: string;
	    variant: string;
	    price?: number;
	    thumb: string;
	    image: string;
	
	    static createFrom(source: any = {}) {
	        return new PreviewCard(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.number = source["number"];
	        this.rarity = source["rarity"];
	        this.game = source["game"];
	        this.variant = source["variant"];
	        this.price = source["price"];
	        this.thumb = source["thumb"];
	        this.image = source["image"];
	    }
	}
	export class PreviewPack {
	    cards: number;
	    slots: setfmt.Slot[];
	    foilChance: number;
	
	    static createFrom(source: any = {}) {
	        return new PreviewPack(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.cards = source["cards"];
	        this.slots = this.convertValues(source["slots"], setfmt.Slot);
	        this.foilChance = source["foilChance"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class PreviewRarity {
	    name: string;
	    game: string;
	    count: number;
	
	    static createFrom(source: any = {}) {
	        return new PreviewRarity(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.game = source["game"];
	        this.count = source["count"];
	    }
	}
	
	export class SealedGame {
	    category: number;
	    name: string;
	
	    static createFrom(source: any = {}) {
	        return new SealedGame(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.category = source["category"];
	        this.name = source["name"];
	    }
	}
	export class SealedGroup {
	    id: number;
	    name: string;
	    code: string;
	    released: string;
	
	    static createFrom(source: any = {}) {
	        return new SealedGroup(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.code = source["code"];
	        this.released = source["released"];
	    }
	}
	export class SealedProduct {
	    id: number;
	    name: string;
	    kind: string;
	    thumb: string;
	    image: string;
	
	    static createFrom(source: any = {}) {
	        return new SealedProduct(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.kind = source["kind"];
	        this.thumb = source["thumb"];
	        this.image = source["image"];
	    }
	}
	export class SetPreview {
	    source: string;
	    code: string;
	    name: string;
	    releasedAt: string;
	    logo: string;
	    cards: number;
	    variants: number;
	    priced: number;
	    value: number;
	    rarities: PreviewRarity[];
	    top: PreviewCard[];
	    all: PreviewCard[];
	    pack: PreviewPack;
	    notes: string[];
	
	    static createFrom(source: any = {}) {
	        return new SetPreview(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.source = source["source"];
	        this.code = source["code"];
	        this.name = source["name"];
	        this.releasedAt = source["releasedAt"];
	        this.logo = source["logo"];
	        this.cards = source["cards"];
	        this.variants = source["variants"];
	        this.priced = source["priced"];
	        this.value = source["value"];
	        this.rarities = this.convertValues(source["rarities"], PreviewRarity);
	        this.top = this.convertValues(source["top"], PreviewCard);
	        this.all = this.convertValues(source["all"], PreviewCard);
	        this.pack = this.convertValues(source["pack"], PreviewPack);
	        this.notes = source["notes"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class SourceInfo {
	    id: string;
	    name: string;
	    game: string;
	    languages: string[];
	    colorLabel: string;
	    colors: Facet[];
	    rarityOrder: string[];
	    sorts: Facet[];
	    variants: boolean;
	    local: boolean;
	    ownArt: boolean;
	
	    static createFrom(source: any = {}) {
	        return new SourceInfo(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.game = source["game"];
	        this.languages = source["languages"];
	        this.colorLabel = source["colorLabel"];
	        this.colors = this.convertValues(source["colors"], Facet);
	        this.rarityOrder = source["rarityOrder"];
	        this.sorts = this.convertValues(source["sorts"], Facet);
	        this.variants = source["variants"];
	        this.local = source["local"];
	        this.ownArt = source["ownArt"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}

}

export namespace installer {
	
	export class Item {
	    id: string;
	    title: string;
	    state: string;
	    message: string;
	
	    static createFrom(source: any = {}) {
	        return new Item(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.title = source["title"];
	        this.state = source["state"];
	        this.message = source["message"];
	    }
	}
	export class State {
	    gameDir: string;
	    found: boolean;
	    running: boolean;
	    ready: boolean;
	    items: Item[];
	    version: string;
	    payload: boolean;
	
	    static createFrom(source: any = {}) {
	        return new State(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.gameDir = source["gameDir"];
	        this.found = source["found"];
	        this.running = source["running"];
	        this.ready = source["ready"];
	        this.items = this.convertValues(source["items"], Item);
	        this.version = source["version"];
	        this.payload = source["payload"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}

}

export namespace library {
	
	export class BackupInfo {
	    name: string;
	    path: string;
	    kind: string;
	    // Go type: time
	    time: any;
	    bytes: number;
	    files: number;
	
	    static createFrom(source: any = {}) {
	        return new BackupInfo(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.path = source["path"];
	        this.kind = source["kind"];
	        this.time = this.convertValues(source["time"], null);
	        this.bytes = source["bytes"];
	        this.files = source["files"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class Pick {
	    kind: string;
	    id: string;
	    paths?: string[];
	
	    static createFrom(source: any = {}) {
	        return new Pick(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.id = source["id"];
	        this.paths = source["paths"];
	    }
	}
	export class Deleted {
	    freed: number;
	    deleted: Pick[];
	
	    static createFrom(source: any = {}) {
	        return new Deleted(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.freed = source["freed"];
	        this.deleted = this.convertValues(source["deleted"], Pick);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ItemInfo {
	    id: string;
	    name: string;
	    kind: string;
	    shared: number;
	    origin?: string;
	    originKind?: string;
	    author?: string;
	    source?: string;
	    cover?: string;
	    icon?: string;
	    look?: content.Look;
	
	    static createFrom(source: any = {}) {
	        return new ItemInfo(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.kind = source["kind"];
	        this.shared = source["shared"];
	        this.origin = source["origin"];
	        this.originKind = source["originKind"];
	        this.author = source["author"];
	        this.source = source["source"];
	        this.cover = source["cover"];
	        this.icon = source["icon"];
	        this.look = this.convertValues(source["look"], content.Look);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	export class PlainSaves {
	    files: number;
	    bytes: number;
	    after: number;
	    gameFiles: number;
	
	    static createFrom(source: any = {}) {
	        return new PlainSaves(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.files = source["files"];
	        this.bytes = source["bytes"];
	        this.after = source["after"];
	        this.gameFiles = source["gameFiles"];
	    }
	}
	export class Progress {
	    message: string;
	    done: number;
	    total: number;
	
	    static createFrom(source: any = {}) {
	        return new Progress(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.message = source["message"];
	        this.done = source["done"];
	        this.total = source["total"];
	    }
	}
	export class UnusedEntry {
	    kind: string;
	    id: string;
	    name: string;
	    size: number;
	    files: number;
	    inCatalog: boolean;
	    note?: string;
	    paths?: string[];
	    origin?: string;
	    originKind?: string;
	    author?: string;
	    source?: string;
	    cover?: string;
	    icon?: string;
	    look?: content.Look;
	
	    static createFrom(source: any = {}) {
	        return new UnusedEntry(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.id = source["id"];
	        this.name = source["name"];
	        this.size = source["size"];
	        this.files = source["files"];
	        this.inCatalog = source["inCatalog"];
	        this.note = source["note"];
	        this.paths = source["paths"];
	        this.origin = source["origin"];
	        this.originKind = source["originKind"];
	        this.author = source["author"];
	        this.source = source["source"];
	        this.cover = source["cover"];
	        this.icon = source["icon"];
	        this.look = this.convertValues(source["look"], content.Look);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class SetupInfo {
	    id: string;
	    name: string;
	    active: boolean;
	    size: number;
	    info: number;
	    saves: number;
	    game: number;
	    other: number;
	    sets: string[];
	    items: ItemInfo[];
	
	    static createFrom(source: any = {}) {
	        return new SetupInfo(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.active = source["active"];
	        this.size = source["size"];
	        this.info = source["info"];
	        this.saves = source["saves"];
	        this.game = source["game"];
	        this.other = source["other"];
	        this.sets = source["sets"];
	        this.items = this.convertValues(source["items"], ItemInfo);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class SetInfo {
	    id: string;
	    name: string;
	    usedBy: string[];
	    shared: number;
	    png: number;
	    pngFiles: number;
	    shrinkTo: number;
	    origin?: string;
	    originKind?: string;
	    author?: string;
	    source?: string;
	    cover?: string;
	    icon?: string;
	    look?: content.Look;
	
	    static createFrom(source: any = {}) {
	        return new SetInfo(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.usedBy = source["usedBy"];
	        this.shared = source["shared"];
	        this.png = source["png"];
	        this.pngFiles = source["pngFiles"];
	        this.shrinkTo = source["shrinkTo"];
	        this.origin = source["origin"];
	        this.originKind = source["originKind"];
	        this.author = source["author"];
	        this.source = source["source"];
	        this.cover = source["cover"];
	        this.icon = source["icon"];
	        this.look = this.convertValues(source["look"], content.Look);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class Report {
	    workspace: number;
	    library: number;
	    assets: number;
	    catalog: number;
	    setupsSize: number;
	    cache: number;
	    gameLibrary: number;
	    libraryLinked: boolean;
	    gameFound: boolean;
	    modReadsLibrary: boolean;
	    sets: SetInfo[];
	    setups: SetupInfo[];
	    unused: UnusedEntry[];
	    storeBytes: number;
	    storeFiles: number;
	    plainSaves: PlainSaves;
	    kept: number;
	    keptDir: string;
	    backups: BackupInfo[];
	
	    static createFrom(source: any = {}) {
	        return new Report(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.workspace = source["workspace"];
	        this.library = source["library"];
	        this.assets = source["assets"];
	        this.catalog = source["catalog"];
	        this.setupsSize = source["setupsSize"];
	        this.cache = source["cache"];
	        this.gameLibrary = source["gameLibrary"];
	        this.libraryLinked = source["libraryLinked"];
	        this.gameFound = source["gameFound"];
	        this.modReadsLibrary = source["modReadsLibrary"];
	        this.sets = this.convertValues(source["sets"], SetInfo);
	        this.setups = this.convertValues(source["setups"], SetupInfo);
	        this.unused = this.convertValues(source["unused"], UnusedEntry);
	        this.storeBytes = source["storeBytes"];
	        this.storeFiles = source["storeFiles"];
	        this.plainSaves = this.convertValues(source["plainSaves"], PlainSaves);
	        this.kept = source["kept"];
	        this.keptDir = source["keptDir"];
	        this.backups = this.convertValues(source["backups"], BackupInfo);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	
	export class ShrinkPreview {
	    card: string;
	    png: string;
	    jpeg: string;
	    pngSize: number;
	    jpegSize: number;
	
	    static createFrom(source: any = {}) {
	        return new ShrinkPreview(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.card = source["card"];
	        this.png = source["png"];
	        this.jpeg = source["jpeg"];
	        this.pngSize = source["pngSize"];
	        this.jpegSize = source["jpegSize"];
	    }
	}

}

export namespace main {
	
	export class AccessoryView {
	    accessories: setfmt.Accessory[];
	    furniture: setfmt.Furniture[];
	    decorations: setfmt.Decoration[];
	    layouts: Record<string, string>;
	    origins: Record<string, origin.Origin>;
	    installed: boolean;
	    warnings: string[];
	    errors: string[];
	
	    static createFrom(source: any = {}) {
	        return new AccessoryView(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.accessories = this.convertValues(source["accessories"], setfmt.Accessory);
	        this.furniture = this.convertValues(source["furniture"], setfmt.Furniture);
	        this.decorations = this.convertValues(source["decorations"], setfmt.Decoration);
	        this.layouts = source["layouts"];
	        this.origins = this.convertValues(source["origins"], origin.Origin, true);
	        this.installed = source["installed"];
	        this.warnings = source["warnings"];
	        this.errors = source["errors"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ArtLayoutStatus {
	    needed: boolean;
	    kinds: string[];
	    sets: number;
	    accessories: boolean;
	    setups: string[];
	    rollbackUrl: string;
	    version: string;
	
	    static createFrom(source: any = {}) {
	        return new ArtLayoutStatus(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.needed = source["needed"];
	        this.kinds = source["kinds"];
	        this.sets = source["sets"];
	        this.accessories = source["accessories"];
	        this.setups = source["setups"];
	        this.rollbackUrl = source["rollbackUrl"];
	        this.version = source["version"];
	    }
	}
	export class BorderChoice {
	    id: string;
	    name: string;
	    icon?: string;
	    window?: number[];
	    layers: setfmt.BorderLayer[];
	    builtIn: boolean;
	
	    static createFrom(source: any = {}) {
	        return new BorderChoice(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.icon = source["icon"];
	        this.window = source["window"];
	        this.layers = this.convertValues(source["layers"], setfmt.BorderLayer);
	        this.builtIn = source["builtIn"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class BorderSaveResult {
	    borders: setfmt.Border[];
	    warnings: string[];
	
	    static createFrom(source: any = {}) {
	        return new BorderSaveResult(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.borders = this.convertValues(source["borders"], setfmt.Border);
	        this.warnings = source["warnings"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class BordersPage {
	    borders: setfmt.Border[];
	    stock: setfmt.Border[];
	
	    static createFrom(source: any = {}) {
	        return new BordersPage(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.borders = this.convertValues(source["borders"], setfmt.Border);
	        this.stock = this.convertValues(source["stock"], setfmt.Border);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class BoxArt {
	    boxTexture: string;
	    boxIcon: string;
	    layout: string;
	
	    static createFrom(source: any = {}) {
	        return new BoxArt(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.boxTexture = source["boxTexture"];
	        this.boxIcon = source["boxIcon"];
	        this.layout = source["layout"];
	    }
	}
	export class BoxLookSave {
	    png: string;
	    twinPng: string;
	    layout: string;
	
	    static createFrom(source: any = {}) {
	        return new BoxLookSave(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.png = source["png"];
	        this.twinPng = source["twinPng"];
	        this.layout = source["layout"];
	    }
	}
	export class BoxLookView {
	    id: string;
	    title: string;
	    group: string;
	    model: string;
	    vanilla: string;
	    file: string;
	    image: string;
	    layout: string;
	    twin: string;
	
	    static createFrom(source: any = {}) {
	        return new BoxLookView(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.title = source["title"];
	        this.group = source["group"];
	        this.model = source["model"];
	        this.vanilla = source["vanilla"];
	        this.file = source["file"];
	        this.image = source["image"];
	        this.layout = source["layout"];
	        this.twin = source["twin"];
	    }
	}
	export class CardBackSave {
	    file: string;
	    crop: number[];
	
	    static createFrom(source: any = {}) {
	        return new CardBackSave(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.file = source["file"];
	        this.crop = source["crop"];
	    }
	}
	export class CardBackSource {
	    file: string;
	    url: string;
	    crop: number[];
	
	    static createFrom(source: any = {}) {
	        return new CardBackSource(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.file = source["file"];
	        this.url = source["url"];
	        this.crop = source["crop"];
	    }
	}
	export class CardBackView {
	    image: string;
	    file: string;
	    source: string;
	    crop: number[];
	    aspect: number;
	
	    static createFrom(source: any = {}) {
	        return new CardBackView(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.image = source["image"];
	        this.file = source["file"];
	        this.source = source["source"];
	        this.crop = source["crop"];
	        this.aspect = source["aspect"];
	    }
	}
	export class ClothesPage {
	    clothes: setfmt.Clothing[];
	    templates: string;
	
	    static createFrom(source: any = {}) {
	        return new ClothesPage(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.clothes = this.convertValues(source["clothes"], setfmt.Clothing);
	        this.templates = source["templates"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ClothingSave {
	    item: setfmt.Clothing;
	    prints: Record<string, string>;
	
	    static createFrom(source: any = {}) {
	        return new ClothingSave(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.item = this.convertValues(source["item"], setfmt.Clothing);
	        this.prints = source["prints"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class CustomersPage {
	    customers: setfmt.Customer[];
	    lines: customers.SetupLines;
	    defaults: customers.Defaults;
	    saved: customers.Saved[];
	    models: Record<string, number>;
	    clothes: setfmt.Clothing[];
	    clothesTemplates: string;
	    charactersTemplates: string;
	    faces: setfmt.SavedFace[];
	    animations: setfmt.Animation[];
	    defaultAnimations: setfmt.Animation[];
	    defaultMoves: Record<string, Array<string>>;
	    momentAnims: Record<string, Array<string>>;
	    momentOff: Record<string, Array<string>>;
	    moments: setfmt.Moment[];
	
	    static createFrom(source: any = {}) {
	        return new CustomersPage(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.customers = this.convertValues(source["customers"], setfmt.Customer);
	        this.lines = this.convertValues(source["lines"], customers.SetupLines);
	        this.defaults = this.convertValues(source["defaults"], customers.Defaults);
	        this.saved = this.convertValues(source["saved"], customers.Saved);
	        this.models = source["models"];
	        this.clothes = this.convertValues(source["clothes"], setfmt.Clothing);
	        this.clothesTemplates = source["clothesTemplates"];
	        this.charactersTemplates = source["charactersTemplates"];
	        this.faces = this.convertValues(source["faces"], setfmt.SavedFace);
	        this.animations = this.convertValues(source["animations"], setfmt.Animation);
	        this.defaultAnimations = this.convertValues(source["defaultAnimations"], setfmt.Animation);
	        this.defaultMoves = source["defaultMoves"];
	        this.momentAnims = source["momentAnims"];
	        this.momentOff = source["momentOff"];
	        this.moments = this.convertValues(source["moments"], setfmt.Moment);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class EPLResult {
	    sets: string[];
	    items: number;
	    icons: importer.IconJob[];
	    problems: string[];
	
	    static createFrom(source: any = {}) {
	        return new EPLResult(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.sets = source["sets"];
	        this.items = source["items"];
	        this.icons = this.convertValues(source["icons"], importer.IconJob);
	        this.problems = source["problems"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class EPLSelection {
	    sets: string[];
	    rarity: Record<string, any>;
	    items: string[];
	    options: importer.Options;
	
	    static createFrom(source: any = {}) {
	        return new EPLSelection(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.sets = source["sets"];
	        this.rarity = source["rarity"];
	        this.items = source["items"];
	        this.options = this.convertValues(source["options"], importer.Options);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class EmployeesPage {
	    employees: setfmt.Employee[];
	    lines: Record<string, Array<string>>;
	    removed: Record<string, Array<string>>;
	    defaults: customers.Defaults;
	    models: Record<string, number>;
	    clothes: setfmt.Clothing[];
	    clothesTemplates: string;
	    faces: setfmt.SavedFace[];
	    animations: setfmt.Animation[];
	    defaultAnimations: setfmt.Animation[];
	    defaultMoves: Record<string, Array<string>>;
	    momentAnims: Record<string, Array<string>>;
	    momentOff: Record<string, Array<string>>;
	    charactersTemplates: string;
	
	    static createFrom(source: any = {}) {
	        return new EmployeesPage(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.employees = this.convertValues(source["employees"], setfmt.Employee);
	        this.lines = source["lines"];
	        this.removed = source["removed"];
	        this.defaults = this.convertValues(source["defaults"], customers.Defaults);
	        this.models = source["models"];
	        this.clothes = this.convertValues(source["clothes"], setfmt.Clothing);
	        this.clothesTemplates = source["clothesTemplates"];
	        this.faces = this.convertValues(source["faces"], setfmt.SavedFace);
	        this.animations = this.convertValues(source["animations"], setfmt.Animation);
	        this.defaultAnimations = this.convertValues(source["defaultAnimations"], setfmt.Animation);
	        this.defaultMoves = source["defaultMoves"];
	        this.momentAnims = source["momentAnims"];
	        this.momentOff = source["momentOff"];
	        this.charactersTemplates = source["charactersTemplates"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ExportResult {
	    file: string;
	    skipped: string[];
	
	    static createFrom(source: any = {}) {
	        return new ExportResult(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.file = source["file"];
	        this.skipped = source["skipped"];
	    }
	}
	export class FigurineSource {
	    model: string;
	    texture: string;
	    name: string;
	    triangles: number;
	    vertices: number;
	    size: number[];
	    warnings: string[];
	    file: string;
	
	    static createFrom(source: any = {}) {
	        return new FigurineSource(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.model = source["model"];
	        this.texture = source["texture"];
	        this.name = source["name"];
	        this.triangles = source["triangles"];
	        this.vertices = source["vertices"];
	        this.size = source["size"];
	        this.warnings = source["warnings"];
	        this.file = source["file"];
	    }
	}
	export class FurniturePaintInfo {
	    template: string;
	    model: uvmap.Model;
	    vanilla: string;
	    parts: setfmt.PaintPart[];
	
	    static createFrom(source: any = {}) {
	        return new FurniturePaintInfo(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.template = source["template"];
	        this.model = this.convertValues(source["model"], uvmap.Model);
	        this.vanilla = source["vanilla"];
	        this.parts = this.convertValues(source["parts"], setfmt.PaintPart);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ImportableSet {
	    code: string;
	    name: string;
	    group: string;
	    releasedAt: string;
	    icon: string;
	    iconMono: boolean;
	    cards: number;
	    main: boolean;
	    imported: boolean;
	    projectId: string;
	
	    static createFrom(source: any = {}) {
	        return new ImportableSet(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.code = source["code"];
	        this.name = source["name"];
	        this.group = source["group"];
	        this.releasedAt = source["releasedAt"];
	        this.icon = source["icon"];
	        this.iconMono = source["iconMono"];
	        this.cards = source["cards"];
	        this.main = source["main"];
	        this.imported = source["imported"];
	        this.projectId = source["projectId"];
	    }
	}
	export class LibraryArtInfo {
	    format: string;
	    width: number;
	    cards: number;
	
	    static createFrom(source: any = {}) {
	        return new LibraryArtInfo(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.format = source["format"];
	        this.width = source["width"];
	        this.cards = source["cards"];
	    }
	}
	export class LibraryDraftItem {
	    item: number[];
	    layout: string;
	    texture: string;
	    icon: string;
	
	    static createFrom(source: any = {}) {
	        return new LibraryDraftItem(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.item = source["item"];
	        this.layout = source["layout"];
	        this.texture = source["texture"];
	        this.icon = source["icon"];
	    }
	}
	export class LibraryDraft {
	    order: string[];
	    deleted: string[];
	    items: LibraryDraftItem[];
	
	    static createFrom(source: any = {}) {
	        return new LibraryDraft(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.order = source["order"];
	        this.deleted = source["deleted"];
	        this.items = this.convertValues(source["items"], LibraryDraftItem);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	export class ModCheck {
	    logFound: boolean;
	    when: string;
	    loaded: boolean;
	    summary: string;
	    errors: string[];
	
	    static createFrom(source: any = {}) {
	        return new ModCheck(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.logFound = source["logFound"];
	        this.when = source["when"];
	        this.loaded = source["loaded"];
	        this.summary = source["summary"];
	        this.errors = source["errors"];
	    }
	}
	export class ModSettingChange {
	    section: string;
	    key: string;
	    value: string;
	
	    static createFrom(source: any = {}) {
	        return new ModSettingChange(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.section = source["section"];
	        this.key = source["key"];
	        this.value = source["value"];
	    }
	}
	export class ModSettingsView {
	    sections: modconfig.Section[];
	    gameRunning: boolean;
	    showWhen: Record<string, modconfig.ShowWhen>;
	    elsewhere: string[];
	    setup: string;
	
	    static createFrom(source: any = {}) {
	        return new ModSettingsView(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.sections = this.convertValues(source["sections"], modconfig.Section);
	        this.gameRunning = source["gameRunning"];
	        this.showWhen = this.convertValues(source["showWhen"], modconfig.ShowWhen, true);
	        this.elsewhere = source["elsewhere"];
	        this.setup = source["setup"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ModelBake {
	    mesh: string;
	    texture: string;
	    triangles: number;
	    size: number[];
	
	    static createFrom(source: any = {}) {
	        return new ModelBake(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.mesh = source["mesh"];
	        this.texture = source["texture"];
	        this.triangles = source["triangles"];
	        this.size = source["size"];
	    }
	}
	export class ModelTextures {
	    color: string;
	    normal: string;
	    normalDirectX: boolean;
	    ao: string;
	
	    static createFrom(source: any = {}) {
	        return new ModelTextures(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.color = source["color"];
	        this.normal = source["normal"];
	        this.normalDirectX = source["normalDirectX"];
	        this.ao = source["ao"];
	    }
	}
	export class PackArtFiles {
	    texture: string;
	    icon: string;
	
	    static createFrom(source: any = {}) {
	        return new PackArtFiles(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.texture = source["texture"];
	        this.icon = source["icon"];
	    }
	}
	export class PickedFile {
	    id: string;
	    name: string;
	
	    static createFrom(source: any = {}) {
	        return new PickedFile(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	    }
	}
	export class PickedProducts {
	    pack?: importer.SealedProduct;
	    box?: importer.SealedProduct;
	
	    static createFrom(source: any = {}) {
	        return new PickedProducts(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.pack = this.convertValues(source["pack"], importer.SealedProduct);
	        this.box = this.convertValues(source["box"], importer.SealedProduct);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ProductPhotoSets {
	    games: importer.SealedGame[];
	    category: number;
	    groups: importer.SealedGroup[];
	    match: number;
	
	    static createFrom(source: any = {}) {
	        return new ProductPhotoSets(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.games = this.convertValues(source["games"], importer.SealedGame);
	        this.category = source["category"];
	        this.groups = this.convertValues(source["groups"], importer.SealedGroup);
	        this.match = source["match"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class SaveResult {
	    issues: setfmt.Issue[];
	    synced: boolean;
	    installState: string;
	    gameRunning: boolean;
	    syncError: string;
	    pictures: Record<string, string>;
	
	    static createFrom(source: any = {}) {
	        return new SaveResult(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.issues = this.convertValues(source["issues"], setfmt.Issue);
	        this.synced = source["synced"];
	        this.installState = source["installState"];
	        this.gameRunning = source["gameRunning"];
	        this.syncError = source["syncError"];
	        this.pictures = source["pictures"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class SetPictureSource {
	    file: string;
	    crop: number[];
	
	    static createFrom(source: any = {}) {
	        return new SetPictureSource(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.file = source["file"];
	        this.crop = source["crop"];
	    }
	}
	export class Settings {
	    gameDir: string;
	    workspace: string;
	    syncedVersion?: string;
	    shrinkRepaired?: boolean;
	    imageFormat?: string;
	    uiScale?: number;
	    layoutTuner?: boolean;
	
	    static createFrom(source: any = {}) {
	        return new Settings(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.gameDir = source["gameDir"];
	        this.workspace = source["workspace"];
	        this.syncedVersion = source["syncedVersion"];
	        this.shrinkRepaired = source["shrinkRepaired"];
	        this.imageFormat = source["imageFormat"];
	        this.uiScale = source["uiScale"];
	        this.layoutTuner = source["layoutTuner"];
	    }
	}
	export class SetupImport {
	    id: string;
	    note: string;
	
	    static createFrom(source: any = {}) {
	        return new SetupImport(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.note = source["note"];
	    }
	}
	export class SetupsView {
	    setups: setups.Summary[];
	    active: string;
	    gameRunning: boolean;
	    gameFound: boolean;
	    steamCloud: boolean;
	    error: string;
	    message: string;
	    pending: boolean;
	    workspace: string;
	
	    static createFrom(source: any = {}) {
	        return new SetupsView(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.setups = this.convertValues(source["setups"], setups.Summary);
	        this.active = source["active"];
	        this.gameRunning = source["gameRunning"];
	        this.gameFound = source["gameFound"];
	        this.steamCloud = source["steamCloud"];
	        this.error = source["error"];
	        this.message = source["message"];
	        this.pending = source["pending"];
	        this.workspace = source["workspace"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ShaderChoice {
	    id: string;
	    name: string;
	    code: string;
	    params: setfmt.ShaderParam[];
	    builtIn: boolean;
	    border?: string;
	    draws?: string;
	    mix?: string;
	    mixStrength?: number;
	
	    static createFrom(source: any = {}) {
	        return new ShaderChoice(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.code = source["code"];
	        this.params = this.convertValues(source["params"], setfmt.ShaderParam);
	        this.builtIn = source["builtIn"];
	        this.border = source["border"];
	        this.draws = source["draws"];
	        this.mix = source["mix"];
	        this.mixStrength = source["mixStrength"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ShaderProblem {
	    id: string;
	    name: string;
	    messages: string;
	
	    static createFrom(source: any = {}) {
	        return new ShaderProblem(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.messages = source["messages"];
	    }
	}
	export class ShaderSaveResult {
	    shaders: setfmt.Shader[];
	    problems: ShaderProblem[];
	    warnings: string[];
	
	    static createFrom(source: any = {}) {
	        return new ShaderSaveResult(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.shaders = this.convertValues(source["shaders"], setfmt.Shader);
	        this.problems = this.convertValues(source["problems"], ShaderProblem);
	        this.warnings = source["warnings"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ShadersPage {
	    shaders: setfmt.Shader[];
	    starters: cardshader.Starter[];
	    tutorial: cardshader.TutorialStep[];
	    stock: cardshader.StockShader[];
	    stockValues: Record<string, any>;
	    maxValues: number;
	    maxImages: number;
	    noTemplate: string;
	
	    static createFrom(source: any = {}) {
	        return new ShadersPage(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.shaders = this.convertValues(source["shaders"], setfmt.Shader);
	        this.starters = this.convertValues(source["starters"], cardshader.Starter);
	        this.tutorial = this.convertValues(source["tutorial"], cardshader.TutorialStep);
	        this.stock = this.convertValues(source["stock"], cardshader.StockShader);
	        this.stockValues = source["stockValues"];
	        this.maxValues = source["maxValues"];
	        this.maxImages = source["maxImages"];
	        this.noTemplate = source["noTemplate"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ShopFile {
	    file: string;
	    name: string;
	    url: string;
	
	    static createFrom(source: any = {}) {
	        return new ShopFile(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.file = source["file"];
	        this.name = source["name"];
	        this.url = source["url"];
	    }
	}
	export class ShopSignText {
	    font: string;
	    fontFile: string;
	    fontUrl: string;
	    color: string;
	    size: number;
	    outline: number;
	    outlineColor: string;
	
	    static createFrom(source: any = {}) {
	        return new ShopSignText(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.font = source["font"];
	        this.fontFile = source["fontFile"];
	        this.fontUrl = source["fontUrl"];
	        this.color = source["color"];
	        this.size = source["size"];
	        this.outline = source["outline"];
	        this.outlineColor = source["outlineColor"];
	    }
	}
	export class ShopPictureSave {
	    file: string;
	    crop: number[];
	    png: string;
	    design: string;
	    items: ShopPictureSave[];
	
	    static createFrom(source: any = {}) {
	        return new ShopPictureSave(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.file = source["file"];
	        this.crop = source["crop"];
	        this.png = source["png"];
	        this.design = source["design"];
	        this.items = this.convertValues(source["items"], ShopPictureSave);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ShopLookSave {
	    pictures: Record<string, ShopPictureSave>;
	    options: Record<string, boolean>;
	    choices: Record<string, string>;
	    showName?: boolean;
	    font?: string;
	    text?: ShopSignText;
	    shopName?: string;
	    cardBack?: CardBackSave;
	    boxes: Record<string, BoxLookSave>;
	
	    static createFrom(source: any = {}) {
	        return new ShopLookSave(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.pictures = this.convertValues(source["pictures"], ShopPictureSave, true);
	        this.options = source["options"];
	        this.choices = source["choices"];
	        this.showName = source["showName"];
	        this.font = source["font"];
	        this.text = this.convertValues(source["text"], ShopSignText);
	        this.shopName = source["shopName"];
	        this.cardBack = this.convertValues(source["cardBack"], CardBackSave);
	        this.boxes = this.convertValues(source["boxes"], BoxLookSave, true);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ShopSignView {
	    showName: boolean;
	    text: ShopSignText;
	    shopName: string;
	
	    static createFrom(source: any = {}) {
	        return new ShopSignView(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.showName = source["showName"];
	        this.text = this.convertValues(source["text"], ShopSignText);
	        this.shopName = source["shopName"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ShopPictureView {
	    image: string;
	    file: string;
	    crop: number[];
	    aspect: number;
	    design: string;
	    items: ShopPictureView[];
	
	    static createFrom(source: any = {}) {
	        return new ShopPictureView(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.image = source["image"];
	        this.file = source["file"];
	        this.crop = source["crop"];
	        this.aspect = source["aspect"];
	        this.design = source["design"];
	        this.items = this.convertValues(source["items"], ShopPictureView);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ShopLookView {
	    pictures: Record<string, ShopPictureView>;
	    options: Record<string, boolean>;
	    choices: Record<string, string>;
	    sign: ShopSignView;
	    layouts: Record<string, string>;
	    cardBack: CardBackView;
	    boxes: BoxLookView[];
	
	    static createFrom(source: any = {}) {
	        return new ShopLookView(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.pictures = this.convertValues(source["pictures"], ShopPictureView, true);
	        this.options = source["options"];
	        this.choices = source["choices"];
	        this.sign = this.convertValues(source["sign"], ShopSignView);
	        this.layouts = source["layouts"];
	        this.cardBack = this.convertValues(source["cardBack"], CardBackView);
	        this.boxes = this.convertValues(source["boxes"], BoxLookView);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	
	export class ShopSignFont {
	    source: string;
	    id: string;
	    name: string;
	
	    static createFrom(source: any = {}) {
	        return new ShopSignFont(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.source = source["source"];
	        this.id = source["id"];
	        this.name = source["name"];
	    }
	}
	
	
	export class SmartArtCard {
	    name: string;
	    image: string;
	    window: number[];
	
	    static createFrom(source: any = {}) {
	        return new SmartArtCard(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.image = source["image"];
	        this.window = source["window"];
	    }
	}
	export class SmartArtSources {
	    packPhoto: string;
	    packName: string;
	    boxPhoto: string;
	    boxName: string;
	    box?: art.DisplayFaces;
	    cards: SmartArtCard[];
	    icon: string;
	    notes: string[];
	
	    static createFrom(source: any = {}) {
	        return new SmartArtSources(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.packPhoto = source["packPhoto"];
	        this.packName = source["packName"];
	        this.boxPhoto = source["boxPhoto"];
	        this.boxName = source["boxName"];
	        this.box = this.convertValues(source["box"], art.DisplayFaces);
	        this.cards = this.convertValues(source["cards"], SmartArtCard);
	        this.icon = source["icon"];
	        this.notes = source["notes"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class SmartChoice {
	    manual: boolean;
	    pack?: importer.SealedProduct;
	    box?: importer.SealedProduct;
	
	    static createFrom(source: any = {}) {
	        return new SmartChoice(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.manual = source["manual"];
	        this.pack = this.convertValues(source["pack"], importer.SealedProduct);
	        this.box = this.convertValues(source["box"], importer.SealedProduct);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class StartupResult {
	    oldLayoutUrl: string;
	    version: string;
	    waiting: string;
	    modUpdated: boolean;
	    repaired: string[];
	
	    static createFrom(source: any = {}) {
	        return new StartupResult(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.oldLayoutUrl = source["oldLayoutUrl"];
	        this.version = source["version"];
	        this.waiting = source["waiting"];
	        this.modUpdated = source["modUpdated"];
	        this.repaired = source["repaired"];
	    }
	}
	export class StorageResult {
	    files: number;
	    freed: number;
	    note: string;
	
	    static createFrom(source: any = {}) {
	        return new StorageResult(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.files = source["files"];
	        this.freed = source["freed"];
	        this.note = source["note"];
	    }
	}
	export class StorageTaskInfo {
	    running: boolean;
	    label: string;
	    progress: library.Progress;
	
	    static createFrom(source: any = {}) {
	        return new StorageTaskInfo(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.running = source["running"];
	        this.label = source["label"];
	        this.progress = this.convertValues(source["progress"], library.Progress);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class SwitchResult {
	    warnings: string[];
	
	    static createFrom(source: any = {}) {
	        return new SwitchResult(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.warnings = source["warnings"];
	    }
	}
	export class TemplatesStatus {
	    ready: boolean;
	    source: string;
	    busy: boolean;
	    message: string;
	    error: string;
	
	    static createFrom(source: any = {}) {
	        return new TemplatesStatus(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.ready = source["ready"];
	        this.source = source["source"];
	        this.busy = source["busy"];
	        this.message = source["message"];
	        this.error = source["error"];
	    }
	}
	export class VersionInfo {
	    version: string;
	    canUpdate: boolean;
	    updatedTo: string;
	    releaseUrl: string;
	
	    static createFrom(source: any = {}) {
	        return new VersionInfo(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.version = source["version"];
	        this.canUpdate = source["canUpdate"];
	        this.updatedTo = source["updatedTo"];
	        this.releaseUrl = source["releaseUrl"];
	    }
	}

}

export namespace modconfig {
	
	export class Entry {
	    section: string;
	    key: string;
	    value: string;
	    type: string;
	    default: string;
	    description: string;
	    min?: number;
	    max?: number;
	    options?: string[];
	    multi?: boolean;
	
	    static createFrom(source: any = {}) {
	        return new Entry(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.section = source["section"];
	        this.key = source["key"];
	        this.value = source["value"];
	        this.type = source["type"];
	        this.default = source["default"];
	        this.description = source["description"];
	        this.min = source["min"];
	        this.max = source["max"];
	        this.options = source["options"];
	        this.multi = source["multi"];
	    }
	}
	export class Section {
	    name: string;
	    entries: Entry[];
	
	    static createFrom(source: any = {}) {
	        return new Section(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.entries = this.convertValues(source["entries"], Entry);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class ShowWhen {
	    setting: string;
	    is: string[];
	
	    static createFrom(source: any = {}) {
	        return new ShowWhen(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.setting = source["setting"];
	        this.is = source["is"];
	    }
	}

}

export namespace origin {
	
	export class Origin {
	    kind: string;
	    mod: string;
	    author?: string;
	    link?: string;
	    package?: string;
	    path?: string;
	    bundle?: string;
	    item?: string;
	    origId?: string;
	    // Go type: time
	    imported: any;
	
	    static createFrom(source: any = {}) {
	        return new Origin(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.mod = source["mod"];
	        this.author = source["author"];
	        this.link = source["link"];
	        this.package = source["package"];
	        this.path = source["path"];
	        this.bundle = source["bundle"];
	        this.item = source["item"];
	        this.origId = source["origId"];
	        this.imported = this.convertValues(source["imported"], null);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}

}

export namespace packsim {
	
	export class Bin {
	    from: number;
	    to: number;
	    packs: number;
	
	    static createFrom(source: any = {}) {
	        return new Bin(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.from = source["from"];
	        this.to = source["to"];
	        this.packs = source["packs"];
	    }
	}
	export class Spread {
	    mean: number;
	    p10: number;
	    p50: number;
	    p90: number;
	    max: number;
	
	    static createFrom(source: any = {}) {
	        return new Spread(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.mean = source["mean"];
	        this.p10 = source["p10"];
	        this.p50 = source["p50"];
	        this.p90 = source["p90"];
	        this.max = source["max"];
	    }
	}
	export class Box {
	    cost: number;
	    marketLow: number;
	    marketHigh: number;
	    value: Spread;
	    boxes: number;
	    beatCost: number;
	
	    static createFrom(source: any = {}) {
	        return new Box(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.cost = source["cost"];
	        this.marketLow = source["marketLow"];
	        this.marketHigh = source["marketHigh"];
	        this.value = this.convertValues(source["value"], Spread);
	        this.boxes = source["boxes"];
	        this.beatCost = source["beatCost"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class CardRow {
	    cardId: string;
	    name: string;
	    rarity: string;
	    pulled: number;
	    oneIn: number;
	
	    static createFrom(source: any = {}) {
	        return new CardRow(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.cardId = source["cardId"];
	        this.name = source["name"];
	        this.rarity = source["rarity"];
	        this.pulled = source["pulled"];
	        this.oneIn = source["oneIn"];
	    }
	}
	export class ChaseRow {
	    cardId: string;
	    name: string;
	    rarity: string;
	    version: string;
	    price: number;
	    pulled: number;
	    oneIn: number;
	
	    static createFrom(source: any = {}) {
	        return new ChaseRow(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.cardId = source["cardId"];
	        this.name = source["name"];
	        this.rarity = source["rarity"];
	        this.version = source["version"];
	        this.price = source["price"];
	        this.pulled = source["pulled"];
	        this.oneIn = source["oneIn"];
	    }
	}
	export class RarityRow {
	    id: string;
	    name: string;
	    cards: number;
	    perPack: number;
	    inPacks: number;
	
	    static createFrom(source: any = {}) {
	        return new RarityRow(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.cards = source["cards"];
	        this.perPack = source["perPack"];
	        this.inPacks = source["inPacks"];
	    }
	}
	export class VersionRow {
	    key: string;
	    name: string;
	    perPack: number;
	    share: number;
	
	    static createFrom(source: any = {}) {
	        return new VersionRow(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.key = source["key"];
	        this.name = source["name"];
	        this.perPack = source["perPack"];
	        this.share = source["share"];
	    }
	}
	export class SlotRow {
	    from: number;
	    to: number;
	    shares: Record<string, number>;
	
	    static createFrom(source: any = {}) {
	        return new SlotRow(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.from = source["from"];
	        this.to = source["to"];
	        this.shares = source["shares"];
	    }
	}
	export class Result {
	    packs: number;
	    cardsPerPack: number;
	    seed: number;
	    warnings: string[];
	    value: Spread;
	    packCost: number;
	    marketLow: number;
	    marketHigh: number;
	    beatCost: number;
	    beatMarket: number;
	    histogram: Bin[];
	    box?: Box;
	    rarities: RarityRow[];
	    slots: SlotRow[];
	    versions: VersionRow[];
	    chase: ChaseRow[];
	    cards: CardRow[];
	
	    static createFrom(source: any = {}) {
	        return new Result(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.packs = source["packs"];
	        this.cardsPerPack = source["cardsPerPack"];
	        this.seed = source["seed"];
	        this.warnings = source["warnings"];
	        this.value = this.convertValues(source["value"], Spread);
	        this.packCost = source["packCost"];
	        this.marketLow = source["marketLow"];
	        this.marketHigh = source["marketHigh"];
	        this.beatCost = source["beatCost"];
	        this.beatMarket = source["beatMarket"];
	        this.histogram = this.convertValues(source["histogram"], Bin);
	        this.box = this.convertValues(source["box"], Box);
	        this.rarities = this.convertValues(source["rarities"], RarityRow);
	        this.slots = this.convertValues(source["slots"], SlotRow);
	        this.versions = this.convertValues(source["versions"], VersionRow);
	        this.chase = this.convertValues(source["chase"], ChaseRow);
	        this.cards = this.convertValues(source["cards"], CardRow);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	

}

export namespace project {
	
	export class CardMeta {
	    scryfallId?: string;
	    sourceId?: string;
	    name?: string;
	    layout?: string;
	    colors?: string[];
	    typeLine?: string;
	    manaCost?: string;
	    cmc?: number;
	    power?: string;
	    toughness?: string;
	    srcRarity?: string;
	    variant?: string[];
	    backName?: string;
	    usd?: number;
	    usdFoil?: number;
	    eur?: number;
	    locked?: boolean;
	
	    static createFrom(source: any = {}) {
	        return new CardMeta(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.scryfallId = source["scryfallId"];
	        this.sourceId = source["sourceId"];
	        this.name = source["name"];
	        this.layout = source["layout"];
	        this.colors = source["colors"];
	        this.typeLine = source["typeLine"];
	        this.manaCost = source["manaCost"];
	        this.cmc = source["cmc"];
	        this.power = source["power"];
	        this.toughness = source["toughness"];
	        this.srcRarity = source["srcRarity"];
	        this.variant = source["variant"];
	        this.backName = source["backName"];
	        this.usd = source["usd"];
	        this.usdFoil = source["usdFoil"];
	        this.eur = source["eur"];
	        this.locked = source["locked"];
	    }
	}
	export class PictureSource {
	    file: string;
	    crop?: number[];
	    out?: string;
	
	    static createFrom(source: any = {}) {
	        return new PictureSource(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.file = source["file"];
	        this.crop = source["crop"];
	        this.out = source["out"];
	    }
	}
	export class Pricing {
	    mode: string;
	    borderCurve: string;
	    tierStep: number;
	    position: number;
	
	    static createFrom(source: any = {}) {
	        return new Pricing(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.mode = source["mode"];
	        this.borderCurve = source["borderCurve"];
	        this.tierStep = source["tierStep"];
	        this.position = source["position"];
	    }
	}
	export class Meta {
	    source: string;
	    scryfallCode?: string;
	    setCode?: string;
	    sourceDir?: string;
	    rarityOrder?: string[];
	    origin?: origin.Origin;
	    lang?: string;
	    releasedAt?: string;
	    // Go type: time
	    importedAt: any;
	    // Go type: time
	    pricesUpdated: any;
	    tier: number;
	    pricing?: Pricing;
	    srcPriceDefaults?: setfmt.PriceDefaults;
	    cards: Record<string, CardMeta>;
	    packArt?: Record<string, any>;
	    pictures?: Record<string, PictureSource>;
	    artKinds?: string[];
	
	    static createFrom(source: any = {}) {
	        return new Meta(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.source = source["source"];
	        this.scryfallCode = source["scryfallCode"];
	        this.setCode = source["setCode"];
	        this.sourceDir = source["sourceDir"];
	        this.rarityOrder = source["rarityOrder"];
	        this.origin = this.convertValues(source["origin"], origin.Origin);
	        this.lang = source["lang"];
	        this.releasedAt = source["releasedAt"];
	        this.importedAt = this.convertValues(source["importedAt"], null);
	        this.pricesUpdated = this.convertValues(source["pricesUpdated"], null);
	        this.tier = source["tier"];
	        this.pricing = this.convertValues(source["pricing"], Pricing);
	        this.srcPriceDefaults = this.convertValues(source["srcPriceDefaults"], setfmt.PriceDefaults);
	        this.cards = this.convertValues(source["cards"], CardMeta, true);
	        this.packArt = source["packArt"];
	        this.pictures = this.convertValues(source["pictures"], PictureSource, true);
	        this.artKinds = source["artKinds"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	
	export class Project {
	    id: string;
	    folder: string;
	    libFolder: string;
	    set?: setfmt.Set;
	    meta?: Meta;
	
	    static createFrom(source: any = {}) {
	        return new Project(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.folder = source["folder"];
	        this.libFolder = source["libFolder"];
	        this.set = this.convertValues(source["set"], setfmt.Set);
	        this.meta = this.convertValues(source["meta"], Meta);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class Summary {
	    id: string;
	    name: string;
	    cards: number;
	    packs: number;
	    source: string;
	    code: string;
	    releasedAt: string;
	    tier: number;
	    // Go type: time
	    modified: any;
	    installed: boolean;
	    installState: string;
	    cover: string;
	    origin?: string;
	    originKind?: string;
	    collection?: string;
	
	    static createFrom(source: any = {}) {
	        return new Summary(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.cards = source["cards"];
	        this.packs = source["packs"];
	        this.source = source["source"];
	        this.code = source["code"];
	        this.releasedAt = source["releasedAt"];
	        this.tier = source["tier"];
	        this.modified = this.convertValues(source["modified"], null);
	        this.installed = source["installed"];
	        this.installState = source["installState"];
	        this.cover = source["cover"];
	        this.origin = source["origin"];
	        this.originKind = source["originKind"];
	        this.collection = source["collection"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}

}

export namespace setfmt {
	
	export class AccessorySpray {
	    strength?: number;
	    duration?: number;
	
	    static createFrom(source: any = {}) {
	        return new AccessorySpray(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.strength = source["strength"];
	        this.duration = source["duration"];
	    }
	}
	export class AccessoryLicense {
	    level: number;
	    price: number;
	    bigLevel?: number;
	    bigPrice?: number;
	
	    static createFrom(source: any = {}) {
	        return new AccessoryLicense(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.level = source["level"];
	        this.price = source["price"];
	        this.bigLevel = source["bigLevel"];
	        this.bigPrice = source["bigPrice"];
	    }
	}
	export class Accessory {
	    id: string;
	    kind: string;
	    name: string;
	    base?: string;
	    texture?: string;
	    icon?: string;
	    mesh?: string;
	    shop?: string;
	    cost?: number;
	    marketMin?: number;
	    marketMax?: number;
	    license: AccessoryLicense;
	    spray?: AccessorySpray;
	
	    static createFrom(source: any = {}) {
	        return new Accessory(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.kind = source["kind"];
	        this.name = source["name"];
	        this.base = source["base"];
	        this.texture = source["texture"];
	        this.icon = source["icon"];
	        this.mesh = source["mesh"];
	        this.shop = source["shop"];
	        this.cost = source["cost"];
	        this.marketMin = source["marketMin"];
	        this.marketMax = source["marketMax"];
	        this.license = this.convertValues(source["license"], AccessoryLicense);
	        this.spray = this.convertValues(source["spray"], AccessorySpray);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class AccessoryKind {
	    kind: string;
	    title: string;
	    one: string;
	    toggle: string;
	    bases: string[];
	    palette: boolean;
	    model: boolean;
	    ownModel: boolean;
	    perBase: boolean;
	    smallBox: boolean;
	
	    static createFrom(source: any = {}) {
	        return new AccessoryKind(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.title = source["title"];
	        this.one = source["one"];
	        this.toggle = source["toggle"];
	        this.bases = source["bases"];
	        this.palette = source["palette"];
	        this.model = source["model"];
	        this.ownModel = source["ownModel"];
	        this.perBase = source["perBase"];
	        this.smallBox = source["smallBox"];
	    }
	}
	
	
	export class AnimKey {
	    t: number;
	    r: number[];
	
	    static createFrom(source: any = {}) {
	        return new AnimKey(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.t = source["t"];
	        this.r = source["r"];
	    }
	}
	export class Animation {
	    id: string;
	    name: string;
	    length: number;
	    mask: string;
	    bones: Record<string, Array<AnimKey>>;
	    femaleBones?: Record<string, Array<AnimKey>>;
	
	    static createFrom(source: any = {}) {
	        return new Animation(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.length = source["length"];
	        this.mask = source["mask"];
	        this.bones = this.convertValues(source["bones"], Array<AnimKey>, true);
	        this.femaleBones = this.convertValues(source["femaleBones"], Array<AnimKey>, true);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class BorderLayer {
	    kind: string;
	    file?: string;
	    opacity: number;
	    shader?: string;
	    clip?: boolean;
	    params?: Record<string, Array<number>>;
	
	    static createFrom(source: any = {}) {
	        return new BorderLayer(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.file = source["file"];
	        this.opacity = source["opacity"];
	        this.shader = source["shader"];
	        this.clip = source["clip"];
	        this.params = source["params"];
	    }
	}
	export class Border {
	    id: string;
	    name: string;
	    icon?: string;
	    window?: number[];
	    layers: BorderLayer[];
	
	    static createFrom(source: any = {}) {
	        return new Border(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.icon = source["icon"];
	        this.window = source["window"];
	        this.layers = this.convertValues(source["layers"], BorderLayer);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	export class BorderSlot {
	    look?: string;
	    foilLook?: string;
	
	    static createFrom(source: any = {}) {
	        return new BorderSlot(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.look = source["look"];
	        this.foilLook = source["foilLook"];
	    }
	}
	export class CardMtg {
	    name: string;
	    typeLine?: string;
	    manaCost?: string;
	    colors?: string[];
	    rarity?: string;
	    cmc?: number;
	    power?: string;
	    toughness?: string;
	    backName?: string;
	
	    static createFrom(source: any = {}) {
	        return new CardMtg(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.typeLine = source["typeLine"];
	        this.manaCost = source["manaCost"];
	        this.colors = source["colors"];
	        this.rarity = source["rarity"];
	        this.cmc = source["cmc"];
	        this.power = source["power"];
	        this.toughness = source["toughness"];
	        this.backName = source["backName"];
	    }
	}
	export class Play {
	    laneAttack: number[];
	    element: string;
	    evolvesFrom?: string;
	    effect?: number[];
	
	    static createFrom(source: any = {}) {
	        return new Play(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.laneAttack = source["laneAttack"];
	        this.element = source["element"];
	        this.evolvesFrom = source["evolvesFrom"];
	        this.effect = source["effect"];
	    }
	}
	export class CardPrice {
	    base: number;
	    foilMultiplier?: number;
	    borderMultipliers?: number[];
	    overrides?: Record<string, number>;
	
	    static createFrom(source: any = {}) {
	        return new CardPrice(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.base = source["base"];
	        this.foilMultiplier = source["foilMultiplier"];
	        this.borderMultipliers = source["borderMultipliers"];
	        this.overrides = source["overrides"];
	    }
	}
	export class EditionLabel {
	    show?: boolean;
	    x?: number;
	    y?: number;
	    size?: number;
	
	    static createFrom(source: any = {}) {
	        return new EditionLabel(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.show = source["show"];
	        this.x = source["x"];
	        this.y = source["y"];
	        this.size = source["size"];
	    }
	}
	export class Card {
	    id: string;
	    name: string;
	    description: string;
	    artist: string;
	    rarity: string;
	    number?: string;
	    image: string;
	    backImage?: string;
	    variants?: string[];
	    versionImages?: Record<string, string>;
	    animation?: string;
	    versionAnimations?: Record<string, string>;
	    versionShaders?: Record<string, string>;
	    versionBorders?: Record<string, string>;
	    editionLabel?: EditionLabel;
	    shaderMask?: string;
	    shaderParams?: Record<string, Array<number>>;
	    price: CardPrice;
	    play: Play;
	    mtg?: CardMtg;
	
	    static createFrom(source: any = {}) {
	        return new Card(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.description = source["description"];
	        this.artist = source["artist"];
	        this.rarity = source["rarity"];
	        this.number = source["number"];
	        this.image = source["image"];
	        this.backImage = source["backImage"];
	        this.variants = source["variants"];
	        this.versionImages = source["versionImages"];
	        this.animation = source["animation"];
	        this.versionAnimations = source["versionAnimations"];
	        this.versionShaders = source["versionShaders"];
	        this.versionBorders = source["versionBorders"];
	        this.editionLabel = this.convertValues(source["editionLabel"], EditionLabel);
	        this.shaderMask = source["shaderMask"];
	        this.shaderParams = source["shaderParams"];
	        this.price = this.convertValues(source["price"], CardPrice);
	        this.play = this.convertValues(source["play"], Play);
	        this.mtg = this.convertValues(source["mtg"], CardMtg);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	
	export class ClothingPart {
	    tint: string;
	    tintR?: string;
	    tintG?: string;
	    tintB?: string;
	    print?: string;
	    design?: number[];
	
	    static createFrom(source: any = {}) {
	        return new ClothingPart(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.tint = source["tint"];
	        this.tintR = source["tintR"];
	        this.tintG = source["tintG"];
	        this.tintB = source["tintB"];
	        this.print = source["print"];
	        this.design = source["design"];
	    }
	}
	export class Clothing {
	    id: string;
	    name: string;
	    body: string;
	    piece: string;
	    parts: ClothingPart[];
	    worn: number;
	    replaces?: string;
	
	    static createFrom(source: any = {}) {
	        return new Clothing(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.body = source["body"];
	        this.piece = source["piece"];
	        this.parts = this.convertValues(source["parts"], ClothingPart);
	        this.worn = source["worn"];
	        this.replaces = source["replaces"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	export class CustomerVoice {
	    pitch: number;
	    tone: number;
	
	    static createFrom(source: any = {}) {
	        return new CustomerVoice(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.pitch = source["pitch"];
	        this.tone = source["tone"];
	    }
	}
	export class CustomerFace {
	    shapes?: Record<string, number>;
	    hair?: string[];
	    hairColor?: string;
	    floats?: Record<string, number>;
	    textures?: Record<string, string>;
	    colors?: Record<string, string>;
	
	    static createFrom(source: any = {}) {
	        return new CustomerFace(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.shapes = source["shapes"];
	        this.hair = source["hair"];
	        this.hairColor = source["hairColor"];
	        this.floats = source["floats"];
	        this.textures = source["textures"];
	        this.colors = source["colors"];
	    }
	}
	export class OutfitSlot {
	    slot: number;
	    piece: string;
	    variant?: string;
	    clothing?: string;
	
	    static createFrom(source: any = {}) {
	        return new OutfitSlot(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.slot = source["slot"];
	        this.piece = source["piece"];
	        this.variant = source["variant"];
	        this.clothing = source["clothing"];
	    }
	}
	export class Customer {
	    id: string;
	    name: string;
	    female?: boolean;
	    model: number;
	    traits: string[];
	    skill: number;
	    lines?: Record<string, Array<string>>;
	    removed?: Record<string, Array<string>>;
	    nickname?: string;
	    anims?: Record<string, Array<string>>;
	    animsOff?: Record<string, Array<string>>;
	    outfit?: OutfitSlot[];
	    face?: CustomerFace;
	    portrait?: string;
	    voice?: CustomerVoice;
	    faceId?: string;
	
	    static createFrom(source: any = {}) {
	        return new Customer(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.female = source["female"];
	        this.model = source["model"];
	        this.traits = source["traits"];
	        this.skill = source["skill"];
	        this.lines = source["lines"];
	        this.removed = source["removed"];
	        this.nickname = source["nickname"];
	        this.anims = source["anims"];
	        this.animsOff = source["animsOff"];
	        this.outfit = this.convertValues(source["outfit"], OutfitSlot);
	        this.face = this.convertValues(source["face"], CustomerFace);
	        this.portrait = source["portrait"];
	        this.voice = this.convertValues(source["voice"], CustomerVoice);
	        this.faceId = source["faceId"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	
	export class Decoration {
	    id: string;
	    kind: string;
	    name: string;
	    price: number;
	    icon?: string;
	    texture?: string;
	    normalMap?: string;
	    roughnessMap?: string;
	    color?: string;
	    smoothness?: number;
	    mesh?: string;
	    mount?: string;
	    tab?: string;
	
	    static createFrom(source: any = {}) {
	        return new Decoration(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.kind = source["kind"];
	        this.name = source["name"];
	        this.price = source["price"];
	        this.icon = source["icon"];
	        this.texture = source["texture"];
	        this.normalMap = source["normalMap"];
	        this.roughnessMap = source["roughnessMap"];
	        this.color = source["color"];
	        this.smoothness = source["smoothness"];
	        this.mesh = source["mesh"];
	        this.mount = source["mount"];
	        this.tab = source["tab"];
	    }
	}
	export class DecorationKind {
	    kind: string;
	    title: string;
	    one: string;
	    toggle: string;
	    surface: boolean;
	
	    static createFrom(source: any = {}) {
	        return new DecorationKind(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.title = source["title"];
	        this.one = source["one"];
	        this.toggle = source["toggle"];
	        this.surface = source["surface"];
	    }
	}
	
	export class Employee {
	    id: string;
	    name: string;
	    female?: boolean;
	    model: number;
	    description?: string;
	    restockSpeed: number;
	    checkoutSpeed: number;
	    walkSpeed?: number;
	    wage: number;
	    hireCost: number;
	    level: number;
	    perks: string[];
	    voice?: CustomerVoice;
	    lines?: Record<string, Array<string>>;
	    removed?: Record<string, Array<string>>;
	    anims?: Record<string, Array<string>>;
	    animsOff?: Record<string, Array<string>>;
	    outfit?: OutfitSlot[];
	    face?: CustomerFace;
	    faceId?: string;
	    portrait?: string;
	
	    static createFrom(source: any = {}) {
	        return new Employee(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.female = source["female"];
	        this.model = source["model"];
	        this.description = source["description"];
	        this.restockSpeed = source["restockSpeed"];
	        this.checkoutSpeed = source["checkoutSpeed"];
	        this.walkSpeed = source["walkSpeed"];
	        this.wage = source["wage"];
	        this.hireCost = source["hireCost"];
	        this.level = source["level"];
	        this.perks = source["perks"];
	        this.voice = this.convertValues(source["voice"], CustomerVoice);
	        this.lines = source["lines"];
	        this.removed = source["removed"];
	        this.anims = source["anims"];
	        this.animsOff = source["animsOff"];
	        this.outfit = this.convertValues(source["outfit"], OutfitSlot);
	        this.face = this.convertValues(source["face"], CustomerFace);
	        this.faceId = source["faceId"];
	        this.portrait = source["portrait"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class FurniturePoint {
	    role: string;
	    pos: number[];
	    rot: number[];
	    scale?: number;
	
	    static createFrom(source: any = {}) {
	        return new FurniturePoint(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.role = source["role"];
	        this.pos = source["pos"];
	        this.rot = source["rot"];
	        this.scale = source["scale"];
	    }
	}
	export class FurnitureArea {
	    pos: number[];
	    size: number[];
	
	    static createFrom(source: any = {}) {
	        return new FurnitureArea(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.pos = source["pos"];
	        this.size = source["size"];
	    }
	}
	export class FurnitureSpot {
	    kind: string;
	    pos: number[];
	    rot: number[];
	    size?: number[];
	    grid?: number[];
	    customer?: number[];
	    priceTag?: number[];
	    boxes?: boolean;
	
	    static createFrom(source: any = {}) {
	        return new FurnitureSpot(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.pos = source["pos"];
	        this.rot = source["rot"];
	        this.size = source["size"];
	        this.grid = source["grid"];
	        this.customer = source["customer"];
	        this.priceTag = source["priceTag"];
	        this.boxes = source["boxes"];
	    }
	}
	export class PaintPart {
	    renderer: string;
	    mesh: string;
	
	    static createFrom(source: any = {}) {
	        return new PaintPart(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.renderer = source["renderer"];
	        this.mesh = source["mesh"];
	    }
	}
	export class FurniturePaint {
	    texture: string;
	    parts: PaintPart[];
	
	    static createFrom(source: any = {}) {
	        return new FurniturePaint(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.texture = source["texture"];
	        this.parts = this.convertValues(source["parts"], PaintPart);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class Furniture {
	    id: string;
	    type: string;
	    name: string;
	    description?: string;
	    base?: string;
	    price?: number;
	    level?: number;
	    decoBonus?: number;
	    icon?: string;
	    texture?: string;
	    tint?: string;
	    mesh?: string;
	    paint?: FurniturePaint;
	    spots?: FurnitureSpot[];
	    area?: FurnitureArea;
	    points?: FurniturePoint[];
	
	    static createFrom(source: any = {}) {
	        return new Furniture(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.type = source["type"];
	        this.name = source["name"];
	        this.description = source["description"];
	        this.base = source["base"];
	        this.price = source["price"];
	        this.level = source["level"];
	        this.decoBonus = source["decoBonus"];
	        this.icon = source["icon"];
	        this.texture = source["texture"];
	        this.tint = source["tint"];
	        this.mesh = source["mesh"];
	        this.paint = this.convertValues(source["paint"], FurniturePaint);
	        this.spots = this.convertValues(source["spots"], FurnitureSpot);
	        this.area = this.convertValues(source["area"], FurnitureArea);
	        this.points = this.convertValues(source["points"], FurniturePoint);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	
	
	
	export class PointRole {
	    role: string;
	    label: string;
	    tip: string;
	    resizable: boolean;
	    kind: string;
	    parent?: boolean;
	
	    static createFrom(source: any = {}) {
	        return new PointRole(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.role = source["role"];
	        this.label = source["label"];
	        this.tip = source["tip"];
	        this.resizable = source["resizable"];
	        this.kind = source["kind"];
	        this.parent = source["parent"];
	    }
	}
	export class FurnitureType {
	    type: string;
	    title: string;
	    one: string;
	    defaultBase: string;
	    spots: string[];
	    points: PointRole[];
	
	    static createFrom(source: any = {}) {
	        return new FurnitureType(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.type = source["type"];
	        this.title = source["title"];
	        this.one = source["one"];
	        this.defaultBase = source["defaultBase"];
	        this.spots = source["spots"];
	        this.points = this.convertValues(source["points"], PointRole);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class Issue {
	    level: string;
	    where: string;
	    message: string;
	
	    static createFrom(source: any = {}) {
	        return new Issue(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.level = source["level"];
	        this.where = source["where"];
	        this.message = source["message"];
	    }
	}
	export class License {
	    packLevel: number;
	    packPrice: number;
	    packBigLevel?: number;
	    packBigPrice?: number;
	    boxLevel: number;
	    boxPrice: number;
	    boxBigLevel?: number;
	    boxBigPrice?: number;
	
	    static createFrom(source: any = {}) {
	        return new License(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.packLevel = source["packLevel"];
	        this.packPrice = source["packPrice"];
	        this.packBigLevel = source["packBigLevel"];
	        this.packBigPrice = source["packBigPrice"];
	        this.boxLevel = source["boxLevel"];
	        this.boxPrice = source["boxPrice"];
	        this.boxBigLevel = source["boxBigLevel"];
	        this.boxBigPrice = source["boxBigPrice"];
	    }
	}
	export class Moment {
	    id: string;
	    label: string;
	
	    static createFrom(source: any = {}) {
	        return new Moment(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.label = source["label"];
	    }
	}
	
	export class Slot {
	    count: number;
	    weights: Record<string, number>;
	
	    static createFrom(source: any = {}) {
	        return new Slot(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.count = source["count"];
	        this.weights = source["weights"];
	    }
	}
	export class Pack {
	    id: string;
	    name: string;
	    boxName?: string;
	    cardsPerPack: number;
	    starter: boolean;
	    hasBox: boolean;
	    packTexture?: string;
	    packIcon?: string;
	    boxTexture?: string;
	    boxIcon?: string;
	    packCost: number;
	    boxCost?: number;
	    marketMin: number;
	    marketMax: number;
	    license: License;
	    slots: Slot[];
	    foilChance: number;
	    borderOdds: Record<string, number>;
	    allowDuplicates: boolean;
	    cards: string[];
	
	    static createFrom(source: any = {}) {
	        return new Pack(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.boxName = source["boxName"];
	        this.cardsPerPack = source["cardsPerPack"];
	        this.starter = source["starter"];
	        this.hasBox = source["hasBox"];
	        this.packTexture = source["packTexture"];
	        this.packIcon = source["packIcon"];
	        this.boxTexture = source["boxTexture"];
	        this.boxIcon = source["boxIcon"];
	        this.packCost = source["packCost"];
	        this.boxCost = source["boxCost"];
	        this.marketMin = source["marketMin"];
	        this.marketMax = source["marketMax"];
	        this.license = this.convertValues(source["license"], License);
	        this.slots = this.convertValues(source["slots"], Slot);
	        this.foilChance = source["foilChance"];
	        this.borderOdds = source["borderOdds"];
	        this.allowDuplicates = source["allowDuplicates"];
	        this.cards = source["cards"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	
	
	export class PriceDefaults {
	    borderMultipliers: number[];
	    foilMultiplier: number;
	    minimum: number;
	
	    static createFrom(source: any = {}) {
	        return new PriceDefaults(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.borderMultipliers = source["borderMultipliers"];
	        this.foilMultiplier = source["foilMultiplier"];
	        this.minimum = source["minimum"];
	    }
	}
	export class Rarity {
	    id: string;
	    name: string;
	    color?: string;
	
	    static createFrom(source: any = {}) {
	        return new Rarity(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.color = source["color"];
	    }
	}
	export class SavedFace {
	    id: string;
	    body: string;
	    model: number;
	    face: CustomerFace;
	    portrait?: string;
	    noWalkIns?: boolean;
	
	    static createFrom(source: any = {}) {
	        return new SavedFace(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.body = source["body"];
	        this.model = source["model"];
	        this.face = this.convertValues(source["face"], CustomerFace);
	        this.portrait = source["portrait"];
	        this.noWalkIns = source["noWalkIns"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class SetMtg {
	    setCode: string;
	
	    static createFrom(source: any = {}) {
	        return new SetMtg(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.setCode = source["setCode"];
	    }
	}
	export class Set {
	    schemaVersion: number;
	    id: string;
	    name: string;
	    collection?: string;
	    released?: string;
	    renderMode: string;
	    frameTemplate: string;
	    cardBack?: string;
	    mtg?: SetMtg;
	    rarities?: Rarity[];
	    priceDefaults: PriceDefaults;
	    variants?: string[];
	    versionShaders?: Record<string, string>;
	    borders?: Record<string, BorderSlot>;
	    editionLabel?: EditionLabel;
	    packs: Pack[];
	    cards: Card[];
	
	    static createFrom(source: any = {}) {
	        return new Set(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.schemaVersion = source["schemaVersion"];
	        this.id = source["id"];
	        this.name = source["name"];
	        this.collection = source["collection"];
	        this.released = source["released"];
	        this.renderMode = source["renderMode"];
	        this.frameTemplate = source["frameTemplate"];
	        this.cardBack = source["cardBack"];
	        this.mtg = this.convertValues(source["mtg"], SetMtg);
	        this.rarities = this.convertValues(source["rarities"], Rarity);
	        this.priceDefaults = this.convertValues(source["priceDefaults"], PriceDefaults);
	        this.variants = source["variants"];
	        this.versionShaders = source["versionShaders"];
	        this.borders = this.convertValues(source["borders"], BorderSlot, true);
	        this.editionLabel = this.convertValues(source["editionLabel"], EditionLabel);
	        this.packs = this.convertValues(source["packs"], Pack);
	        this.cards = this.convertValues(source["cards"], Card);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	export class ShaderParam {
	    name: string;
	    kind: string;
	    value?: number[];
	    min?: number;
	    max?: number;
	    image?: string;
	
	    static createFrom(source: any = {}) {
	        return new ShaderParam(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.kind = source["kind"];
	        this.value = source["value"];
	        this.min = source["min"];
	        this.max = source["max"];
	        this.image = source["image"];
	    }
	}
	export class Shader {
	    id: string;
	    name: string;
	    code: string;
	    params?: ShaderParam[];
	    draws?: string;
	    mix?: string;
	    mixStrength?: number;
	    bundle?: string;
	    built?: string;
	    icon?: string;
	
	    static createFrom(source: any = {}) {
	        return new Shader(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.code = source["code"];
	        this.params = this.convertValues(source["params"], ShaderParam);
	        this.draws = source["draws"];
	        this.mix = source["mix"];
	        this.mixStrength = source["mixStrength"];
	        this.bundle = source["bundle"];
	        this.built = source["built"];
	        this.icon = source["icon"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	

}

export namespace setups {
	
	export class Summary {
	    id: string;
	    name: string;
	    description: string;
	    // Go type: time
	    created: any;
	    folder: string;
	    active: boolean;
	    sets: number;
	    accessories: number;
	    furniture: number;
	    decorations: number;
	    hasSaves: boolean;
	
	    static createFrom(source: any = {}) {
	        return new Summary(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.name = source["name"];
	        this.description = source["description"];
	        this.created = this.convertValues(source["created"], null);
	        this.folder = source["folder"];
	        this.active = source["active"];
	        this.sets = source["sets"];
	        this.accessories = source["accessories"];
	        this.furniture = source["furniture"];
	        this.decorations = source["decorations"];
	        this.hasSaves = source["hasSaves"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}

}

export namespace share {
	
	export class Imported {
	    kind: string;
	    id: string;
	    name: string;
	    origId?: string;
	
	    static createFrom(source: any = {}) {
	        return new Imported(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.id = source["id"];
	        this.name = source["name"];
	        this.origId = source["origId"];
	    }
	}
	export class Item {
	    kind: string;
	    id: string;
	    name: string;
	    sub?: string;
	    origin?: origin.Origin;
	
	    static createFrom(source: any = {}) {
	        return new Item(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.id = source["id"];
	        this.name = source["name"];
	        this.sub = source["sub"];
	        this.origin = this.convertValues(source["origin"], origin.Origin);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class Manifest {
	    format: string;
	    formatVersion: number;
	    studioVersion?: string;
	    // Go type: time
	    exported: any;
	    items: Item[];
	    name?: string;
	    description?: string;
	    sets: number;
	    accessories?: number;
	    furniture?: number;
	    decorations?: number;
	
	    static createFrom(source: any = {}) {
	        return new Manifest(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.format = source["format"];
	        this.formatVersion = source["formatVersion"];
	        this.studioVersion = source["studioVersion"];
	        this.exported = this.convertValues(source["exported"], null);
	        this.items = this.convertValues(source["items"], Item);
	        this.name = source["name"];
	        this.description = source["description"];
	        this.sets = source["sets"];
	        this.accessories = source["accessories"];
	        this.furniture = source["furniture"];
	        this.decorations = source["decorations"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class Pick {
	    kind: string;
	    id: string;
	
	    static createFrom(source: any = {}) {
	        return new Pick(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.id = source["id"];
	    }
	}
	export class Source {
	    name: string;
	    author: string;
	    link: string;
	
	    static createFrom(source: any = {}) {
	        return new Source(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.author = source["author"];
	        this.link = source["link"];
	    }
	}
	export class PreviewItem {
	    kind: string;
	    id: string;
	    name: string;
	    sub?: string;
	    origin?: origin.Origin;
	    newId: string;
	
	    static createFrom(source: any = {}) {
	        return new PreviewItem(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.id = source["id"];
	        this.name = source["name"];
	        this.sub = source["sub"];
	        this.origin = this.convertValues(source["origin"], origin.Origin);
	        this.newId = source["newId"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class Preview {
	    file: string;
	    items: PreviewItem[];
	    source: Source;
	    studio: string;
	
	    static createFrom(source: any = {}) {
	        return new Preview(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.file = source["file"];
	        this.items = this.convertValues(source["items"], PreviewItem);
	        this.source = this.convertValues(source["source"], Source);
	        this.studio = source["studio"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	
	export class Result {
	    items: Imported[];
	    added: number;
	
	    static createFrom(source: any = {}) {
	        return new Result(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.items = this.convertValues(source["items"], Imported);
	        this.added = source["added"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class Selection {
	    picks: Pick[];
	    source: Source;
	    addHere: boolean;
	
	    static createFrom(source: any = {}) {
	        return new Selection(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.picks = this.convertValues(source["picks"], Pick);
	        this.source = this.convertValues(source["source"], Source);
	        this.addHere = source["addHere"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class SetupInfo {
	    file: string;
	    manifest?: Manifest;
	
	    static createFrom(source: any = {}) {
	        return new SetupInfo(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.file = source["file"];
	        this.manifest = this.convertValues(source["manifest"], Manifest);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}

}

export namespace unityfs {
	
	export class PPtr {
	    FileID: number;
	    PathID: number;
	
	    static createFrom(source: any = {}) {
	        return new PPtr(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.FileID = source["FileID"];
	        this.PathID = source["PathID"];
	    }
	}
	export class TMPGlyph {
	    u: number;
	    w: number;
	    h: number;
	    bx: number;
	    by: number;
	    adv: number;
	    rect: number[];
	
	    static createFrom(source: any = {}) {
	        return new TMPGlyph(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.u = source["u"];
	        this.w = source["w"];
	        this.h = source["h"];
	        this.bx = source["bx"];
	        this.by = source["by"];
	        this.adv = source["adv"];
	        this.rect = source["rect"];
	    }
	}
	export class TMPFont {
	    name: string;
	    family: string;
	    pointSize: number;
	    lineHeight: number;
	    ascent: number;
	    descent: number;
	    glyphs: TMPGlyph[];
	    atlasWidth: number;
	    atlasHeight: number;
	    gradientScale: number;
	
	    static createFrom(source: any = {}) {
	        return new TMPFont(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.name = source["name"];
	        this.family = source["family"];
	        this.pointSize = source["pointSize"];
	        this.lineHeight = source["lineHeight"];
	        this.ascent = source["ascent"];
	        this.descent = source["descent"];
	        this.glyphs = this.convertValues(source["glyphs"], TMPGlyph);
	        this.atlasWidth = source["atlasWidth"];
	        this.atlasHeight = source["atlasHeight"];
	        this.gradientScale = source["gradientScale"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}

}

export namespace updater {
	
	export class Release {
	    version: string;
	    notes: string;
	    url: string;
	    size: number;
	    sha256: string;
	    page: string;
	
	    static createFrom(source: any = {}) {
	        return new Release(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.version = source["version"];
	        this.notes = source["notes"];
	        this.url = source["url"];
	        this.size = source["size"];
	        this.sha256 = source["sha256"];
	        this.page = source["page"];
	    }
	}

}

export namespace uvmap {
	
	export class Base {
	    id: string;
	    label: string;
	    texture: string;
	    targets?: Record<string, Array<Target>>;
	
	    static createFrom(source: any = {}) {
	        return new Base(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.label = source["label"];
	        this.texture = source["texture"];
	        this.targets = this.convertValues(source["targets"], Array<Target>, true);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class Target {
	    rect: number[];
	    src: number[];
	    flipX?: boolean;
	    flipY?: boolean;
	    transpose?: boolean;
	    bleed?: boolean;
	    part?: string;
	    shape?: number[][];
	
	    static createFrom(source: any = {}) {
	        return new Target(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.rect = source["rect"];
	        this.src = source["src"];
	        this.flipX = source["flipX"];
	        this.flipY = source["flipY"];
	        this.transpose = source["transpose"];
	        this.bleed = source["bleed"];
	        this.part = source["part"];
	        this.shape = source["shape"];
	    }
	}
	export class Face {
	    id: string;
	    label: string;
	    net: number[];
	    hidden?: boolean;
	    shown?: number[];
	    targets: Target[];
	
	    static createFrom(source: any = {}) {
	        return new Face(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.id = source["id"];
	        this.label = source["label"];
	        this.net = source["net"];
	        this.hidden = source["hidden"];
	        this.shown = source["shown"];
	        this.targets = this.convertValues(source["targets"], Target);
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class View {
	    label: string;
	    net: number[];
	
	    static createFrom(source: any = {}) {
	        return new View(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.label = source["label"];
	        this.net = source["net"];
	    }
	}
	export class PreviewPart {
	    mesh: string;
	    url?: string;
	    texture?: string;
	    glass?: boolean;
	
	    static createFrom(source: any = {}) {
	        return new PreviewPart(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.mesh = source["mesh"];
	        this.url = source["url"];
	        this.texture = source["texture"];
	        this.glass = source["glass"];
	    }
	}
	export class Model {
	    kind: string;
	    mesh: string;
	    textureSize: number;
	    size: number[];
	    faces: Face[];
	    palette?: boolean;
	    preview: PreviewPart[];
	    icon: string;
	    bases?: Base[];
	    exact?: boolean;
	    projected?: boolean;
	    views?: View[];
	    density?: number;
	    turn?: number;
	
	    static createFrom(source: any = {}) {
	        return new Model(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.kind = source["kind"];
	        this.mesh = source["mesh"];
	        this.textureSize = source["textureSize"];
	        this.size = source["size"];
	        this.faces = this.convertValues(source["faces"], Face);
	        this.palette = source["palette"];
	        this.preview = this.convertValues(source["preview"], PreviewPart);
	        this.icon = source["icon"];
	        this.bases = this.convertValues(source["bases"], Base);
	        this.exact = source["exact"];
	        this.projected = source["projected"];
	        this.views = this.convertValues(source["views"], View);
	        this.density = source["density"];
	        this.turn = source["turn"];
	    }
	
		convertValues(a: any, classs: any, asMap: boolean = false): any {
		    if (!a) {
		        return a;
		    }
		    if (a.slice && a.map) {
		        return (a as any[]).map(elem => this.convertValues(elem, classs));
		    } else if ("object" === typeof a) {
		        if (asMap) {
		            for (const key of Object.keys(a)) {
		                a[key] = new classs(a[key]);
		            }
		            return a;
		        }
		        return new classs(a);
		    }
		    return a;
		}
	}
	export class NetCopy {
	    Version: number;
	    From: string;
	    To: string;
	    Area: number[];
	    DX: number;
	    DY: number;
	
	    static createFrom(source: any = {}) {
	        return new NetCopy(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.Version = source["Version"];
	        this.From = source["From"];
	        this.To = source["To"];
	        this.Area = source["Area"];
	        this.DX = source["DX"];
	        this.DY = source["DY"];
	    }
	}
	export class NetMove {
	    Version: number;
	    From: number;
	    DX: number;
	
	    static createFrom(source: any = {}) {
	        return new NetMove(source);
	    }
	
	    constructor(source: any = {}) {
	        if ('string' === typeof source) source = JSON.parse(source);
	        this.Version = source["Version"];
	        this.From = source["From"];
	        this.DX = source["DX"];
	    }
	}
	
	

}

