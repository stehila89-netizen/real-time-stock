import { RuleRequest } from './rule.model'

/** A rule Claude translated and the server validated. Nothing is saved until the user approves it. */
export interface RulePreview {
  rule: RuleRequest
}
