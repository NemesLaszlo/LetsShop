// @ts-check
import eslint from '@eslint/js';
import angular from 'angular-eslint';
import { defineConfig, globalIgnores } from 'eslint/config';
import { readdirSync } from 'node:fs';
import tseslint from 'typescript-eslint';

// The application moves from core/, shared/, layout/, api/ and features/ to components/, services/ and the folders next to
// them. Until every area has moved, there are rules for both.

const fromArea = {
  regex: '^@components/(?!common/)',
  message:
    'An area does not import from another one. What two of them need goes to components/common/ or services/.',
};
const upwards = {
  regex: '^\\.\\./(?!(\\.\\./)*(api/|core/|shared/|app\\.))',
  message: 'Use the alias of the folder, such as @components/ or @services/. Only ./ is relative.',
};
const fromData = {
  regex: 'services/api/(generated|demo)',
  message: 'Use the class of the area in services/api/, which converts dates and pages.',
};

const betweenFeatures =
  'A feature does not import from another one. What two of them need goes to shared/.';

const fromFeature = {
  regex: '/features/',
  message: 'Nothing depends on a feature, except the routes in app.routes.ts.',
};
const fromServer = {
  regex: 'api/(generated|server)',
  message:
    'Use the abstract class of the area, which also has demo data and converts dates and pages.',
};

const noMatDialog = {
  regex: '^@angular/material/dialog$',
  importNames: ['MatDialog'],
  message: 'Open it with DialogService, which never loses the result.',
};

/** @returns {import('eslint').Linter.RulesRecord} */
function noImport(...patterns) {
  return { 'no-restricted-imports': ['error', { patterns: [...patterns, noMatDialog] }] };
}

export default defineConfig([
  globalIgnores([
    'dist',
    '.angular',
    'test-results',
    'playwright-report',
    'src/app/services/api/generated',
  ]),
  {
    files: ['**/*.ts'],
    extends: [
      eslint.configs.recommended,
      tseslint.configs.recommended,
      tseslint.configs.stylistic,
      angular.configs.tsRecommended,
    ],
    processor: angular.processInlineTemplates,
    rules: {
      '@angular-eslint/component-selector': [
        'error',
        { type: 'element', prefix: 'app', style: 'kebab-case' },
      ],
      '@angular-eslint/directive-selector': [
        'error',
        { type: 'attribute', prefix: 'app', style: 'camelCase' },
      ],
      '@angular-eslint/prefer-signals': 'error',
      '@typescript-eslint/no-explicit-any': 'error',
      eqeqeq: 'error',
      'no-console': 'error',
    },
  },
  // The HTML and the styles of a component have files of their own.
  {
    files: ['src/app/components/**/*.ts'],
    ignores: ['**/*.spec.ts'],
    rules: {
      '@angular-eslint/component-max-inline-declarations': [
        'error',
        { template: 0, styles: 0, animations: 0 },
      ],
    },
  },
  // Areas do not know each other, so that each can be built, changed or removed alone. Each knows its own folder.
  ...readdirSync(new URL('src/app/components', import.meta.url)).map((area) => ({
    files: [`src/app/components/${area}/**/*.ts`],
    rules: noImport(
      { ...fromArea, regex: `^@components/(?!(common|${area})/)` },
      upwards,
      fromFeature,
      fromData,
    ),
  })),
  {
    files: ['src/app/{constants,directives,guards,helpers,pipes,services}/**/*.ts'],
    ignores: ['src/app/services/api/**'],
    rules: noImport(fromArea, upwards, fromFeature, fromData),
  },
  {
    files: ['src/app/services/api/**/*.ts'],
    rules: noImport(fromArea, upwards, fromFeature),
  },
  {
    files: ['src/app/services/dialog/dialog.service.ts'],
    rules: { 'no-restricted-imports': 'off' },
  },
  // Features do not know each other either.
  {
    files: ['src/app/features/**/*.ts'],
    rules: noImport(
      { regex: '^(\\.\\./)+(?!\\.\\./|api/|core/|layout/|shared/)', message: betweenFeatures },
      fromArea,
      fromServer,
    ),
  },
  {
    files: ['src/app/api/**/*.ts'],
    rules: noImport(fromArea, fromFeature),
  },
  {
    files: ['src/app/{core,layout,shared}/**/*.ts'],
    rules: noImport(fromArea, fromFeature, fromServer),
  },
  {
    files: ['**/*.html'],
    extends: [angular.configs.templateRecommended, angular.configs.templateAccessibility],
    rules: {
      '@angular-eslint/template/button-has-type': 'error',
      '@angular-eslint/template/prefer-control-flow': 'error',
      '@angular-eslint/template/prefer-self-closing-tags': 'error',
    },
  },
]);
