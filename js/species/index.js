import deepmaw from './deepmaw.js';
import gormaul from './gormaul.js';
import skritch from './skritch.js';
import ferrox from './ferrox.js';
import abyssal from './abyssal.js';
import { BETA } from '../channel.js';

export default { deepmaw, gormaul, skritch, ferrox, ...(BETA ? { abyssal } : {}) };
