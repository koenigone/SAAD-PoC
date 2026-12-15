// Icons and photos exported from the Figma file (frontend/src/assets/figma).
import alert from './figma/icon-alert.svg'
import bullet from './figma/bullet.svg'
import chartActive from './figma/icon-chart-active.svg'
import chartInactive from './figma/icon-chart-inactive.svg'
import check from './figma/icon-check.svg'
import checkCircle from './figma/icon-check-circle.svg'
import chevron from './figma/icon-chevron.svg'
import clock from './figma/icon-clock.svg'
import clock22 from './figma/icon-clock-22.svg'
import cross from './figma/icon-cross.svg'
import dash from './figma/icon-dash.svg'
import dot from './figma/icon-dot.svg'
import exit from './figma/icon-exit.svg'
import help from './figma/icon-help.svg'
import info48 from './figma/icon-info-48.svg'
import infoBadge from './figma/icon-info-badge.svg'
import infoNotice from './figma/icon-info-notice.svg'
import registerActive from './figma/icon-register-active.svg'
import registerInactive from './figma/icon-register-inactive.svg'
import shield24 from './figma/icon-shield-24.svg'
import shield28 from './figma/icon-shield-28.svg'
import shield48 from './figma/icon-shield-48.svg'
import shield64 from './figma/icon-shield-64.svg'
import brandPanel from './figma/brand-panel.jpg'
import coverFlowersDesktop from './figma/cover-flowers-desktop.jpg'
import coverFlowersMobile from './figma/cover-flowers-mobile.jpg'
import coverLake from './figma/cover-lake.jpg'
import coverLakeDesktop from './figma/cover-lake-desktop.jpg'
import coverMountainLake from './figma/cover-mountain-lake.jpg'
import heroMobile from './figma/hero-mobile.jpg'
import moduleThumbnail from './figma/module-thumbnail.jpg'
import coverForestLake from './figma/cover-forest-lake.jpg'
import coverForestLakeDesktop from './figma/cover-forest-lake-desktop.jpg'
import coverForestLakeSide from './figma/cover-forest-lake-side.jpg'
import thumbForestLake from './figma/thumb-forest-lake.jpg'
import coverLakeTree from './figma/cover-lake-tree.jpg'
import coverLakeTreeDesktop from './figma/cover-lake-tree-desktop.jpg'
import coverLakeTreeSide from './figma/cover-lake-tree-side.jpg'
import thumbLakeTree from './figma/thumb-lake-tree.jpg'

export const icons = {
  alert, bullet, chartActive, chartInactive, check, checkCircle, chevron, clock, clock22, cross, dash, dot, exit, help,
  info48, infoBadge, infoNotice, registerActive, registerInactive, shield24, shield28, shield48, shield64,
}

export const photos = {
  brandPanel, coverFlowersDesktop, coverFlowersMobile, coverLake, coverLakeDesktop, coverMountainLake, heroMobile,
  moduleThumbnail,
}

/** The photos that represent one module: the session card cover (mobile, desktop), the side cards and the select thumbnail. */
export interface ModuleArt {
  cover: string
  coverDesktop: string
  side: string
  thumbnail: string
}

const moduleArtSets: ModuleArt[] = [
  { cover: coverLake, coverDesktop: coverLakeDesktop, side: coverMountainLake, thumbnail: moduleThumbnail },
  { cover: coverForestLake, coverDesktop: coverForestLakeDesktop, side: coverForestLakeSide, thumbnail: thumbForestLake },
  { cover: coverLakeTree, coverDesktop: coverLakeTreeDesktop, side: coverLakeTreeSide, thumbnail: thumbLakeTree },
]

// Decoration only. The seeded modules get one photo each; any other module gets one picked from its code.
const byCode: Record<string, number> = { SAAD5001: 0, MIT5002: 1, ASE5003: 2 }

export function moduleArt(moduleCode: string | undefined): ModuleArt {
  if (!moduleCode) return moduleArtSets[0]!
  const index = byCode[moduleCode] ?? [...moduleCode].reduce((sum, c) => sum + c.charCodeAt(0), 0) % moduleArtSets.length
  return moduleArtSets[index]!
}
