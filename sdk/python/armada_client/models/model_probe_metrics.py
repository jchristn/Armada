from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelProbeMetrics")

_WIRE_NAMES = camel_names(
    "ConfiguredContextTokens",
    "ServedContextTokens",
    "ContextMismatch",
    "Compliant",
    "Checked",
    "RepairNeeded",
    "WorkerResultCompliant",
    "JudgeVerdictCompliant",
    "JudgeSectionsCompliant",
    "ArchitectPlanCompliant",
    "Violations",
    "EmDashes",
    "SmartQuotes",
    "AnsiCodes",
    "OtherNonAscii",
    "MalformedCalls",
    "ErrorRecovered",
    "Looping",
    "FirstOutputMs4k",
    "OutputTokensPerSecond4k",
    "FirstOutputMs32k",
    "OutputTokensPerSecond32k",
    "SuggestedRequestTimeoutSeconds",
    "SuggestedInactivityTimeoutSeconds",
    "SuggestedStallTimeoutSeconds",
    "DistinctOutputs",
    "AnswerAgreement",
    "MinSimilarity",
)


@_attrs_define
class ModelProbeMetrics:
    """
    Attributes:
        configured_context_tokens (int | None | Unset):
        served_context_tokens (int | None | Unset):
        context_mismatch (bool | None | Unset):
        compliant (int | None | Unset):
        checked (int | None | Unset):
        repair_needed (int | None | Unset):
        worker_result_compliant (bool | None | Unset):
        judge_verdict_compliant (bool | None | Unset):
        judge_sections_compliant (bool | None | Unset):
        architect_plan_compliant (bool | None | Unset):
        violations (int | None | Unset):
        em_dashes (int | None | Unset):
        smart_quotes (int | None | Unset):
        ansi_codes (int | None | Unset):
        other_non_ascii (int | None | Unset):
        malformed_calls (int | None | Unset):
        error_recovered (bool | None | Unset):
        looping (bool | None | Unset):
        first_output_ms_4_k (int | None | Unset):
        output_tokens_per_second_4_k (float | None | Unset):
        first_output_ms_32_k (int | None | Unset):
        output_tokens_per_second_32_k (float | None | Unset):
        suggested_request_timeout_seconds (int | None | Unset):
        suggested_inactivity_timeout_seconds (int | None | Unset):
        suggested_stall_timeout_seconds (int | None | Unset):
        distinct_outputs (int | None | Unset):
        answer_agreement (bool | None | Unset):
        min_similarity (float | None | Unset):
    """

    configured_context_tokens: int | None | Unset = UNSET
    served_context_tokens: int | None | Unset = UNSET
    context_mismatch: bool | None | Unset = UNSET
    compliant: int | None | Unset = UNSET
    checked: int | None | Unset = UNSET
    repair_needed: int | None | Unset = UNSET
    worker_result_compliant: bool | None | Unset = UNSET
    judge_verdict_compliant: bool | None | Unset = UNSET
    judge_sections_compliant: bool | None | Unset = UNSET
    architect_plan_compliant: bool | None | Unset = UNSET
    violations: int | None | Unset = UNSET
    em_dashes: int | None | Unset = UNSET
    smart_quotes: int | None | Unset = UNSET
    ansi_codes: int | None | Unset = UNSET
    other_non_ascii: int | None | Unset = UNSET
    malformed_calls: int | None | Unset = UNSET
    error_recovered: bool | None | Unset = UNSET
    looping: bool | None | Unset = UNSET
    first_output_ms_4_k: int | None | Unset = UNSET
    output_tokens_per_second_4_k: float | None | Unset = UNSET
    first_output_ms_32_k: int | None | Unset = UNSET
    output_tokens_per_second_32_k: float | None | Unset = UNSET
    suggested_request_timeout_seconds: int | None | Unset = UNSET
    suggested_inactivity_timeout_seconds: int | None | Unset = UNSET
    suggested_stall_timeout_seconds: int | None | Unset = UNSET
    distinct_outputs: int | None | Unset = UNSET
    answer_agreement: bool | None | Unset = UNSET
    min_similarity: float | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        configured_context_tokens: int | None | Unset
        if isinstance(self.configured_context_tokens, Unset):
            configured_context_tokens = UNSET
        else:
            configured_context_tokens = self.configured_context_tokens

        served_context_tokens: int | None | Unset
        if isinstance(self.served_context_tokens, Unset):
            served_context_tokens = UNSET
        else:
            served_context_tokens = self.served_context_tokens

        context_mismatch: bool | None | Unset
        if isinstance(self.context_mismatch, Unset):
            context_mismatch = UNSET
        else:
            context_mismatch = self.context_mismatch

        compliant: int | None | Unset
        if isinstance(self.compliant, Unset):
            compliant = UNSET
        else:
            compliant = self.compliant

        checked: int | None | Unset
        if isinstance(self.checked, Unset):
            checked = UNSET
        else:
            checked = self.checked

        repair_needed: int | None | Unset
        if isinstance(self.repair_needed, Unset):
            repair_needed = UNSET
        else:
            repair_needed = self.repair_needed

        worker_result_compliant: bool | None | Unset
        if isinstance(self.worker_result_compliant, Unset):
            worker_result_compliant = UNSET
        else:
            worker_result_compliant = self.worker_result_compliant

        judge_verdict_compliant: bool | None | Unset
        if isinstance(self.judge_verdict_compliant, Unset):
            judge_verdict_compliant = UNSET
        else:
            judge_verdict_compliant = self.judge_verdict_compliant

        judge_sections_compliant: bool | None | Unset
        if isinstance(self.judge_sections_compliant, Unset):
            judge_sections_compliant = UNSET
        else:
            judge_sections_compliant = self.judge_sections_compliant

        architect_plan_compliant: bool | None | Unset
        if isinstance(self.architect_plan_compliant, Unset):
            architect_plan_compliant = UNSET
        else:
            architect_plan_compliant = self.architect_plan_compliant

        violations: int | None | Unset
        if isinstance(self.violations, Unset):
            violations = UNSET
        else:
            violations = self.violations

        em_dashes: int | None | Unset
        if isinstance(self.em_dashes, Unset):
            em_dashes = UNSET
        else:
            em_dashes = self.em_dashes

        smart_quotes: int | None | Unset
        if isinstance(self.smart_quotes, Unset):
            smart_quotes = UNSET
        else:
            smart_quotes = self.smart_quotes

        ansi_codes: int | None | Unset
        if isinstance(self.ansi_codes, Unset):
            ansi_codes = UNSET
        else:
            ansi_codes = self.ansi_codes

        other_non_ascii: int | None | Unset
        if isinstance(self.other_non_ascii, Unset):
            other_non_ascii = UNSET
        else:
            other_non_ascii = self.other_non_ascii

        malformed_calls: int | None | Unset
        if isinstance(self.malformed_calls, Unset):
            malformed_calls = UNSET
        else:
            malformed_calls = self.malformed_calls

        error_recovered: bool | None | Unset
        if isinstance(self.error_recovered, Unset):
            error_recovered = UNSET
        else:
            error_recovered = self.error_recovered

        looping: bool | None | Unset
        if isinstance(self.looping, Unset):
            looping = UNSET
        else:
            looping = self.looping

        first_output_ms_4_k: int | None | Unset
        if isinstance(self.first_output_ms_4_k, Unset):
            first_output_ms_4_k = UNSET
        else:
            first_output_ms_4_k = self.first_output_ms_4_k

        output_tokens_per_second_4_k: float | None | Unset
        if isinstance(self.output_tokens_per_second_4_k, Unset):
            output_tokens_per_second_4_k = UNSET
        else:
            output_tokens_per_second_4_k = self.output_tokens_per_second_4_k

        first_output_ms_32_k: int | None | Unset
        if isinstance(self.first_output_ms_32_k, Unset):
            first_output_ms_32_k = UNSET
        else:
            first_output_ms_32_k = self.first_output_ms_32_k

        output_tokens_per_second_32_k: float | None | Unset
        if isinstance(self.output_tokens_per_second_32_k, Unset):
            output_tokens_per_second_32_k = UNSET
        else:
            output_tokens_per_second_32_k = self.output_tokens_per_second_32_k

        suggested_request_timeout_seconds: int | None | Unset
        if isinstance(self.suggested_request_timeout_seconds, Unset):
            suggested_request_timeout_seconds = UNSET
        else:
            suggested_request_timeout_seconds = self.suggested_request_timeout_seconds

        suggested_inactivity_timeout_seconds: int | None | Unset
        if isinstance(self.suggested_inactivity_timeout_seconds, Unset):
            suggested_inactivity_timeout_seconds = UNSET
        else:
            suggested_inactivity_timeout_seconds = self.suggested_inactivity_timeout_seconds

        suggested_stall_timeout_seconds: int | None | Unset
        if isinstance(self.suggested_stall_timeout_seconds, Unset):
            suggested_stall_timeout_seconds = UNSET
        else:
            suggested_stall_timeout_seconds = self.suggested_stall_timeout_seconds

        distinct_outputs: int | None | Unset
        if isinstance(self.distinct_outputs, Unset):
            distinct_outputs = UNSET
        else:
            distinct_outputs = self.distinct_outputs

        answer_agreement: bool | None | Unset
        if isinstance(self.answer_agreement, Unset):
            answer_agreement = UNSET
        else:
            answer_agreement = self.answer_agreement

        min_similarity: float | None | Unset
        if isinstance(self.min_similarity, Unset):
            min_similarity = UNSET
        else:
            min_similarity = self.min_similarity

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if configured_context_tokens is not UNSET:
            field_dict["ConfiguredContextTokens"] = configured_context_tokens
        if served_context_tokens is not UNSET:
            field_dict["ServedContextTokens"] = served_context_tokens
        if context_mismatch is not UNSET:
            field_dict["ContextMismatch"] = context_mismatch
        if compliant is not UNSET:
            field_dict["Compliant"] = compliant
        if checked is not UNSET:
            field_dict["Checked"] = checked
        if repair_needed is not UNSET:
            field_dict["RepairNeeded"] = repair_needed
        if worker_result_compliant is not UNSET:
            field_dict["WorkerResultCompliant"] = worker_result_compliant
        if judge_verdict_compliant is not UNSET:
            field_dict["JudgeVerdictCompliant"] = judge_verdict_compliant
        if judge_sections_compliant is not UNSET:
            field_dict["JudgeSectionsCompliant"] = judge_sections_compliant
        if architect_plan_compliant is not UNSET:
            field_dict["ArchitectPlanCompliant"] = architect_plan_compliant
        if violations is not UNSET:
            field_dict["Violations"] = violations
        if em_dashes is not UNSET:
            field_dict["EmDashes"] = em_dashes
        if smart_quotes is not UNSET:
            field_dict["SmartQuotes"] = smart_quotes
        if ansi_codes is not UNSET:
            field_dict["AnsiCodes"] = ansi_codes
        if other_non_ascii is not UNSET:
            field_dict["OtherNonAscii"] = other_non_ascii
        if malformed_calls is not UNSET:
            field_dict["MalformedCalls"] = malformed_calls
        if error_recovered is not UNSET:
            field_dict["ErrorRecovered"] = error_recovered
        if looping is not UNSET:
            field_dict["Looping"] = looping
        if first_output_ms_4_k is not UNSET:
            field_dict["FirstOutputMs4k"] = first_output_ms_4_k
        if output_tokens_per_second_4_k is not UNSET:
            field_dict["OutputTokensPerSecond4k"] = output_tokens_per_second_4_k
        if first_output_ms_32_k is not UNSET:
            field_dict["FirstOutputMs32k"] = first_output_ms_32_k
        if output_tokens_per_second_32_k is not UNSET:
            field_dict["OutputTokensPerSecond32k"] = output_tokens_per_second_32_k
        if suggested_request_timeout_seconds is not UNSET:
            field_dict["SuggestedRequestTimeoutSeconds"] = suggested_request_timeout_seconds
        if suggested_inactivity_timeout_seconds is not UNSET:
            field_dict["SuggestedInactivityTimeoutSeconds"] = suggested_inactivity_timeout_seconds
        if suggested_stall_timeout_seconds is not UNSET:
            field_dict["SuggestedStallTimeoutSeconds"] = suggested_stall_timeout_seconds
        if distinct_outputs is not UNSET:
            field_dict["DistinctOutputs"] = distinct_outputs
        if answer_agreement is not UNSET:
            field_dict["AnswerAgreement"] = answer_agreement
        if min_similarity is not UNSET:
            field_dict["MinSimilarity"] = min_similarity

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_configured_context_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        configured_context_tokens = _parse_configured_context_tokens(d.pop("ConfiguredContextTokens", UNSET))

        def _parse_served_context_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        served_context_tokens = _parse_served_context_tokens(d.pop("ServedContextTokens", UNSET))

        def _parse_context_mismatch(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        context_mismatch = _parse_context_mismatch(d.pop("ContextMismatch", UNSET))

        def _parse_compliant(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        compliant = _parse_compliant(d.pop("Compliant", UNSET))

        def _parse_checked(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        checked = _parse_checked(d.pop("Checked", UNSET))

        def _parse_repair_needed(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        repair_needed = _parse_repair_needed(d.pop("RepairNeeded", UNSET))

        def _parse_worker_result_compliant(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        worker_result_compliant = _parse_worker_result_compliant(d.pop("WorkerResultCompliant", UNSET))

        def _parse_judge_verdict_compliant(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        judge_verdict_compliant = _parse_judge_verdict_compliant(d.pop("JudgeVerdictCompliant", UNSET))

        def _parse_judge_sections_compliant(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        judge_sections_compliant = _parse_judge_sections_compliant(d.pop("JudgeSectionsCompliant", UNSET))

        def _parse_architect_plan_compliant(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        architect_plan_compliant = _parse_architect_plan_compliant(d.pop("ArchitectPlanCompliant", UNSET))

        def _parse_violations(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        violations = _parse_violations(d.pop("Violations", UNSET))

        def _parse_em_dashes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        em_dashes = _parse_em_dashes(d.pop("EmDashes", UNSET))

        def _parse_smart_quotes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        smart_quotes = _parse_smart_quotes(d.pop("SmartQuotes", UNSET))

        def _parse_ansi_codes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        ansi_codes = _parse_ansi_codes(d.pop("AnsiCodes", UNSET))

        def _parse_other_non_ascii(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        other_non_ascii = _parse_other_non_ascii(d.pop("OtherNonAscii", UNSET))

        def _parse_malformed_calls(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        malformed_calls = _parse_malformed_calls(d.pop("MalformedCalls", UNSET))

        def _parse_error_recovered(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        error_recovered = _parse_error_recovered(d.pop("ErrorRecovered", UNSET))

        def _parse_looping(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        looping = _parse_looping(d.pop("Looping", UNSET))

        def _parse_first_output_ms_4_k(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_output_ms_4_k = _parse_first_output_ms_4_k(d.pop("FirstOutputMs4k", UNSET))

        def _parse_output_tokens_per_second_4_k(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        output_tokens_per_second_4_k = _parse_output_tokens_per_second_4_k(d.pop("OutputTokensPerSecond4k", UNSET))

        def _parse_first_output_ms_32_k(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_output_ms_32_k = _parse_first_output_ms_32_k(d.pop("FirstOutputMs32k", UNSET))

        def _parse_output_tokens_per_second_32_k(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        output_tokens_per_second_32_k = _parse_output_tokens_per_second_32_k(d.pop("OutputTokensPerSecond32k", UNSET))

        def _parse_suggested_request_timeout_seconds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        suggested_request_timeout_seconds = _parse_suggested_request_timeout_seconds(
            d.pop("SuggestedRequestTimeoutSeconds", UNSET)
        )

        def _parse_suggested_inactivity_timeout_seconds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        suggested_inactivity_timeout_seconds = _parse_suggested_inactivity_timeout_seconds(
            d.pop("SuggestedInactivityTimeoutSeconds", UNSET)
        )

        def _parse_suggested_stall_timeout_seconds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        suggested_stall_timeout_seconds = _parse_suggested_stall_timeout_seconds(
            d.pop("SuggestedStallTimeoutSeconds", UNSET)
        )

        def _parse_distinct_outputs(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        distinct_outputs = _parse_distinct_outputs(d.pop("DistinctOutputs", UNSET))

        def _parse_answer_agreement(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        answer_agreement = _parse_answer_agreement(d.pop("AnswerAgreement", UNSET))

        def _parse_min_similarity(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        min_similarity = _parse_min_similarity(d.pop("MinSimilarity", UNSET))

        model_probe_metrics = cls(
            configured_context_tokens=configured_context_tokens,
            served_context_tokens=served_context_tokens,
            context_mismatch=context_mismatch,
            compliant=compliant,
            checked=checked,
            repair_needed=repair_needed,
            worker_result_compliant=worker_result_compliant,
            judge_verdict_compliant=judge_verdict_compliant,
            judge_sections_compliant=judge_sections_compliant,
            architect_plan_compliant=architect_plan_compliant,
            violations=violations,
            em_dashes=em_dashes,
            smart_quotes=smart_quotes,
            ansi_codes=ansi_codes,
            other_non_ascii=other_non_ascii,
            malformed_calls=malformed_calls,
            error_recovered=error_recovered,
            looping=looping,
            first_output_ms_4_k=first_output_ms_4_k,
            output_tokens_per_second_4_k=output_tokens_per_second_4_k,
            first_output_ms_32_k=first_output_ms_32_k,
            output_tokens_per_second_32_k=output_tokens_per_second_32_k,
            suggested_request_timeout_seconds=suggested_request_timeout_seconds,
            suggested_inactivity_timeout_seconds=suggested_inactivity_timeout_seconds,
            suggested_stall_timeout_seconds=suggested_stall_timeout_seconds,
            distinct_outputs=distinct_outputs,
            answer_agreement=answer_agreement,
            min_similarity=min_similarity,
        )

        model_probe_metrics.additional_properties = d
        return model_probe_metrics

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
