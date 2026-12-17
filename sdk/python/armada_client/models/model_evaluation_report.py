from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.model_evaluation_count import ModelEvaluationCount
    from ..models.model_evaluation_employee_outcome import ModelEvaluationEmployeeOutcome
    from ..models.model_evaluation_narrative import ModelEvaluationNarrative


T = TypeVar("T", bound="ModelEvaluationReport")

_WIRE_NAMES = camel_names(
    "RunId",
    "Complete",
    "BatteryTokensUsed",
    "Packs",
    "Employees",
    "EvaluatorExplicit",
    "Warnings",
    "Notes",
    "Probes",
    "EmployeeOutcomes",
    "Narrative",
    "CreatedUtc",
    "IncompleteReason",
    "CandidateFamily",
    "BatteryRunId",
    "BatteryCaptainId",
    "BatteryStatus",
    "EvaluatorCaptainId",
    "EvaluatorCaptainName",
    "EvaluatorFamily",
    "ProfileId",
    "ProfileRevisionId",
)


@_attrs_define
class ModelEvaluationReport:
    """
    Attributes:
        run_id (str):
        complete (bool):
        battery_tokens_used (int):
        packs (list[str]):
        employees (list[str]):
        evaluator_explicit (bool):
        warnings (list[str]):
        notes (list[str]):
        probes (list[ModelEvaluationCount]):
        employee_outcomes (list[ModelEvaluationEmployeeOutcome]):
        narrative (ModelEvaluationNarrative):
        created_utc (datetime.datetime):
        incomplete_reason (None | str | Unset):
        candidate_family (None | str | Unset):
        battery_run_id (None | str | Unset):
        battery_captain_id (None | str | Unset):
        battery_status (None | str | Unset):
        evaluator_captain_id (None | str | Unset):
        evaluator_captain_name (None | str | Unset):
        evaluator_family (None | str | Unset):
        profile_id (None | str | Unset):
        profile_revision_id (None | str | Unset):
    """

    run_id: str
    complete: bool
    battery_tokens_used: int
    packs: list[str]
    employees: list[str]
    evaluator_explicit: bool
    warnings: list[str]
    notes: list[str]
    probes: list[ModelEvaluationCount]
    employee_outcomes: list[ModelEvaluationEmployeeOutcome]
    narrative: ModelEvaluationNarrative
    created_utc: datetime.datetime
    incomplete_reason: None | str | Unset = UNSET
    candidate_family: None | str | Unset = UNSET
    battery_run_id: None | str | Unset = UNSET
    battery_captain_id: None | str | Unset = UNSET
    battery_status: None | str | Unset = UNSET
    evaluator_captain_id: None | str | Unset = UNSET
    evaluator_captain_name: None | str | Unset = UNSET
    evaluator_family: None | str | Unset = UNSET
    profile_id: None | str | Unset = UNSET
    profile_revision_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        run_id = self.run_id

        complete = self.complete

        battery_tokens_used = self.battery_tokens_used

        packs = self.packs

        employees = self.employees

        evaluator_explicit = self.evaluator_explicit

        warnings = self.warnings

        notes = self.notes

        probes = []
        for probes_item_data in self.probes:
            probes_item = probes_item_data.to_dict()
            probes.append(probes_item)

        employee_outcomes = []
        for employee_outcomes_item_data in self.employee_outcomes:
            employee_outcomes_item = employee_outcomes_item_data.to_dict()
            employee_outcomes.append(employee_outcomes_item)

        narrative = self.narrative.to_dict()

        created_utc = utc_text(self.created_utc)

        incomplete_reason: None | str | Unset
        if isinstance(self.incomplete_reason, Unset):
            incomplete_reason = UNSET
        else:
            incomplete_reason = self.incomplete_reason

        candidate_family: None | str | Unset
        if isinstance(self.candidate_family, Unset):
            candidate_family = UNSET
        else:
            candidate_family = self.candidate_family

        battery_run_id: None | str | Unset
        if isinstance(self.battery_run_id, Unset):
            battery_run_id = UNSET
        else:
            battery_run_id = self.battery_run_id

        battery_captain_id: None | str | Unset
        if isinstance(self.battery_captain_id, Unset):
            battery_captain_id = UNSET
        else:
            battery_captain_id = self.battery_captain_id

        battery_status: None | str | Unset
        if isinstance(self.battery_status, Unset):
            battery_status = UNSET
        else:
            battery_status = self.battery_status

        evaluator_captain_id: None | str | Unset
        if isinstance(self.evaluator_captain_id, Unset):
            evaluator_captain_id = UNSET
        else:
            evaluator_captain_id = self.evaluator_captain_id

        evaluator_captain_name: None | str | Unset
        if isinstance(self.evaluator_captain_name, Unset):
            evaluator_captain_name = UNSET
        else:
            evaluator_captain_name = self.evaluator_captain_name

        evaluator_family: None | str | Unset
        if isinstance(self.evaluator_family, Unset):
            evaluator_family = UNSET
        else:
            evaluator_family = self.evaluator_family

        profile_id: None | str | Unset
        if isinstance(self.profile_id, Unset):
            profile_id = UNSET
        else:
            profile_id = self.profile_id

        profile_revision_id: None | str | Unset
        if isinstance(self.profile_revision_id, Unset):
            profile_revision_id = UNSET
        else:
            profile_revision_id = self.profile_revision_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RunId": run_id,
                "Complete": complete,
                "BatteryTokensUsed": battery_tokens_used,
                "Packs": packs,
                "Employees": employees,
                "EvaluatorExplicit": evaluator_explicit,
                "Warnings": warnings,
                "Notes": notes,
                "Probes": probes,
                "EmployeeOutcomes": employee_outcomes,
                "Narrative": narrative,
                "CreatedUtc": created_utc,
            }
        )
        if incomplete_reason is not UNSET:
            field_dict["IncompleteReason"] = incomplete_reason
        if candidate_family is not UNSET:
            field_dict["CandidateFamily"] = candidate_family
        if battery_run_id is not UNSET:
            field_dict["BatteryRunId"] = battery_run_id
        if battery_captain_id is not UNSET:
            field_dict["BatteryCaptainId"] = battery_captain_id
        if battery_status is not UNSET:
            field_dict["BatteryStatus"] = battery_status
        if evaluator_captain_id is not UNSET:
            field_dict["EvaluatorCaptainId"] = evaluator_captain_id
        if evaluator_captain_name is not UNSET:
            field_dict["EvaluatorCaptainName"] = evaluator_captain_name
        if evaluator_family is not UNSET:
            field_dict["EvaluatorFamily"] = evaluator_family
        if profile_id is not UNSET:
            field_dict["ProfileId"] = profile_id
        if profile_revision_id is not UNSET:
            field_dict["ProfileRevisionId"] = profile_revision_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_evaluation_count import ModelEvaluationCount  # noqa: PLC0415
        from ..models.model_evaluation_employee_outcome import ModelEvaluationEmployeeOutcome  # noqa: PLC0415
        from ..models.model_evaluation_narrative import ModelEvaluationNarrative  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        run_id = d.pop("RunId")

        complete = d.pop("Complete")

        battery_tokens_used = d.pop("BatteryTokensUsed")

        packs = cast(list[str], d.pop("Packs"))

        employees = cast(list[str], d.pop("Employees"))

        evaluator_explicit = d.pop("EvaluatorExplicit")

        warnings = cast(list[str], d.pop("Warnings"))

        notes = cast(list[str], d.pop("Notes"))

        probes = []
        _probes = d.pop("Probes")
        for probes_item_data in _probes:
            probes_item = ModelEvaluationCount.from_dict(probes_item_data)

            probes.append(probes_item)

        employee_outcomes = []
        _employee_outcomes = d.pop("EmployeeOutcomes")
        for employee_outcomes_item_data in _employee_outcomes:
            employee_outcomes_item = ModelEvaluationEmployeeOutcome.from_dict(employee_outcomes_item_data)

            employee_outcomes.append(employee_outcomes_item)

        narrative = ModelEvaluationNarrative.from_dict(d.pop("Narrative"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_incomplete_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        incomplete_reason = _parse_incomplete_reason(d.pop("IncompleteReason", UNSET))

        def _parse_candidate_family(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        candidate_family = _parse_candidate_family(d.pop("CandidateFamily", UNSET))

        def _parse_battery_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        battery_run_id = _parse_battery_run_id(d.pop("BatteryRunId", UNSET))

        def _parse_battery_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        battery_captain_id = _parse_battery_captain_id(d.pop("BatteryCaptainId", UNSET))

        def _parse_battery_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        battery_status = _parse_battery_status(d.pop("BatteryStatus", UNSET))

        def _parse_evaluator_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        evaluator_captain_id = _parse_evaluator_captain_id(d.pop("EvaluatorCaptainId", UNSET))

        def _parse_evaluator_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        evaluator_captain_name = _parse_evaluator_captain_name(d.pop("EvaluatorCaptainName", UNSET))

        def _parse_evaluator_family(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        evaluator_family = _parse_evaluator_family(d.pop("EvaluatorFamily", UNSET))

        def _parse_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        profile_id = _parse_profile_id(d.pop("ProfileId", UNSET))

        def _parse_profile_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        profile_revision_id = _parse_profile_revision_id(d.pop("ProfileRevisionId", UNSET))

        model_evaluation_report = cls(
            run_id=run_id,
            complete=complete,
            battery_tokens_used=battery_tokens_used,
            packs=packs,
            employees=employees,
            evaluator_explicit=evaluator_explicit,
            warnings=warnings,
            notes=notes,
            probes=probes,
            employee_outcomes=employee_outcomes,
            narrative=narrative,
            created_utc=created_utc,
            incomplete_reason=incomplete_reason,
            candidate_family=candidate_family,
            battery_run_id=battery_run_id,
            battery_captain_id=battery_captain_id,
            battery_status=battery_status,
            evaluator_captain_id=evaluator_captain_id,
            evaluator_captain_name=evaluator_captain_name,
            evaluator_family=evaluator_family,
            profile_id=profile_id,
            profile_revision_id=profile_revision_id,
        )

        model_evaluation_report.additional_properties = d
        return model_evaluation_report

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
