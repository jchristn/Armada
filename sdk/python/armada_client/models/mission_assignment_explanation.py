from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.captain_target_source_enum import CaptainTargetSourceEnum
from ..models.captain_tier_enum import CaptainTierEnum
from ..models.duty_enum import DutyEnum
from ..models.mission_status_enum import MissionStatusEnum
from ..models.routing_chooser_enum import RoutingChooserEnum
from ..models.size_band_enum import SizeBandEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.assignment_candidate import AssignmentCandidate
    from ..models.captain_target import CaptainTarget
    from ..models.first_pass_rate import FirstPassRate


T = TypeVar("T", bound="MissionAssignmentExplanation")

_WIRE_NAMES = camel_names(
    "MissionId",
    "Status",
    "Duty",
    "EmployeeReason",
    "Chooser",
    "Summary",
    "TierUpCount",
    "PassedOver",
    "TrackRecord",
    "EmployeeId",
    "EmployeeName",
    "CaptainId",
    "CaptainName",
    "Runtime",
    "Model",
    "LoginId",
    "Tier",
    "ReasonCode",
    "Target",
    "TargetSource",
    "FitResult",
    "SizeBand",
    "TieredUpFromModel",
    "DecisionId",
    "DecidedUtc",
)


@_attrs_define
class MissionAssignmentExplanation:
    """
    Attributes:
        mission_id (str):
        status (MissionStatusEnum):
        duty (DutyEnum):
        employee_reason (str):
        chooser (RoutingChooserEnum):
        summary (str):
        tier_up_count (int):
        passed_over (list[AssignmentCandidate]):
        track_record (list[FirstPassRate]):
        employee_id (None | str | Unset):
        employee_name (None | str | Unset):
        captain_id (None | str | Unset):
        captain_name (None | str | Unset):
        runtime (AgentRuntimeEnum | None | Unset):
        model (None | str | Unset):
        login_id (None | str | Unset):
        tier (CaptainTierEnum | None | Unset):
        reason_code (None | str | Unset):
        target (CaptainTarget | None | Unset):
        target_source (CaptainTargetSourceEnum | None | Unset):
        fit_result (None | str | Unset):
        size_band (None | SizeBandEnum | Unset):
        tiered_up_from_model (None | str | Unset):
        decision_id (None | str | Unset):
        decided_utc (datetime.datetime | None | Unset):
    """

    mission_id: str
    status: MissionStatusEnum
    duty: DutyEnum
    employee_reason: str
    chooser: RoutingChooserEnum
    summary: str
    tier_up_count: int
    passed_over: list[AssignmentCandidate]
    track_record: list[FirstPassRate]
    employee_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    runtime: AgentRuntimeEnum | None | Unset = UNSET
    model: None | str | Unset = UNSET
    login_id: None | str | Unset = UNSET
    tier: CaptainTierEnum | None | Unset = UNSET
    reason_code: None | str | Unset = UNSET
    target: CaptainTarget | None | Unset = UNSET
    target_source: CaptainTargetSourceEnum | None | Unset = UNSET
    fit_result: None | str | Unset = UNSET
    size_band: None | SizeBandEnum | Unset = UNSET
    tiered_up_from_model: None | str | Unset = UNSET
    decision_id: None | str | Unset = UNSET
    decided_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_target import CaptainTarget  # noqa: PLC0415

        mission_id = self.mission_id

        status = self.status.value

        duty = self.duty.value

        employee_reason = self.employee_reason

        chooser = self.chooser.value

        summary = self.summary

        tier_up_count = self.tier_up_count

        passed_over = []
        for passed_over_item_data in self.passed_over:
            passed_over_item = passed_over_item_data.to_dict()
            passed_over.append(passed_over_item)

        track_record = []
        for track_record_item_data in self.track_record:
            track_record_item = track_record_item_data.to_dict()
            track_record.append(track_record_item)

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        runtime: None | str | Unset
        if isinstance(self.runtime, Unset):
            runtime = UNSET
        elif isinstance(self.runtime, AgentRuntimeEnum):
            runtime = self.runtime.value
        else:
            runtime = self.runtime

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        tier: None | str | Unset
        if isinstance(self.tier, Unset):
            tier = UNSET
        elif isinstance(self.tier, CaptainTierEnum):
            tier = self.tier.value
        else:
            tier = self.tier

        reason_code: None | str | Unset
        if isinstance(self.reason_code, Unset):
            reason_code = UNSET
        else:
            reason_code = self.reason_code

        target: dict[str, Any] | None | Unset
        if isinstance(self.target, Unset):
            target = UNSET
        elif isinstance(self.target, CaptainTarget):
            target = self.target.to_dict()
        else:
            target = self.target

        target_source: None | str | Unset
        if isinstance(self.target_source, Unset):
            target_source = UNSET
        elif isinstance(self.target_source, CaptainTargetSourceEnum):
            target_source = self.target_source.value
        else:
            target_source = self.target_source

        fit_result: None | str | Unset
        if isinstance(self.fit_result, Unset):
            fit_result = UNSET
        else:
            fit_result = self.fit_result

        size_band: None | str | Unset
        if isinstance(self.size_band, Unset):
            size_band = UNSET
        elif isinstance(self.size_band, SizeBandEnum):
            size_band = self.size_band.value
        else:
            size_band = self.size_band

        tiered_up_from_model: None | str | Unset
        if isinstance(self.tiered_up_from_model, Unset):
            tiered_up_from_model = UNSET
        else:
            tiered_up_from_model = self.tiered_up_from_model

        decision_id: None | str | Unset
        if isinstance(self.decision_id, Unset):
            decision_id = UNSET
        else:
            decision_id = self.decision_id

        decided_utc: None | str | Unset
        if isinstance(self.decided_utc, Unset):
            decided_utc = UNSET
        elif isinstance(self.decided_utc, datetime.datetime):
            decided_utc = utc_text(self.decided_utc)
        else:
            decided_utc = self.decided_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionId": mission_id,
                "Status": status,
                "Duty": duty,
                "EmployeeReason": employee_reason,
                "Chooser": chooser,
                "Summary": summary,
                "TierUpCount": tier_up_count,
                "PassedOver": passed_over,
                "TrackRecord": track_record,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if model is not UNSET:
            field_dict["Model"] = model
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if tier is not UNSET:
            field_dict["Tier"] = tier
        if reason_code is not UNSET:
            field_dict["ReasonCode"] = reason_code
        if target is not UNSET:
            field_dict["Target"] = target
        if target_source is not UNSET:
            field_dict["TargetSource"] = target_source
        if fit_result is not UNSET:
            field_dict["FitResult"] = fit_result
        if size_band is not UNSET:
            field_dict["SizeBand"] = size_band
        if tiered_up_from_model is not UNSET:
            field_dict["TieredUpFromModel"] = tiered_up_from_model
        if decision_id is not UNSET:
            field_dict["DecisionId"] = decision_id
        if decided_utc is not UNSET:
            field_dict["DecidedUtc"] = decided_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.assignment_candidate import AssignmentCandidate  # noqa: PLC0415
        from ..models.captain_target import CaptainTarget  # noqa: PLC0415
        from ..models.first_pass_rate import FirstPassRate  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        status = MissionStatusEnum(d.pop("Status"))

        duty = DutyEnum(d.pop("Duty"))

        employee_reason = d.pop("EmployeeReason")

        chooser = RoutingChooserEnum(d.pop("Chooser"))

        summary = d.pop("Summary")

        tier_up_count = d.pop("TierUpCount")

        passed_over = []
        _passed_over = d.pop("PassedOver")
        for passed_over_item_data in _passed_over:
            passed_over_item = AssignmentCandidate.from_dict(passed_over_item_data)

            passed_over.append(passed_over_item)

        track_record = []
        _track_record = d.pop("TrackRecord")
        for track_record_item_data in _track_record:
            track_record_item = FirstPassRate.from_dict(track_record_item_data)

            track_record.append(track_record_item)

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        def _parse_runtime(data: object) -> AgentRuntimeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                runtime_type_0 = AgentRuntimeEnum(data)

                return runtime_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AgentRuntimeEnum | None | Unset, data)

        runtime = _parse_runtime(d.pop("Runtime", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        def _parse_tier(data: object) -> CaptainTierEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                tier_type_0 = CaptainTierEnum(data)

                return tier_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTierEnum | None | Unset, data)

        tier = _parse_tier(d.pop("Tier", UNSET))

        def _parse_reason_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason_code = _parse_reason_code(d.pop("ReasonCode", UNSET))

        def _parse_target(data: object) -> CaptainTarget | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                target_type_0 = CaptainTarget.from_dict(data)

                return target_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTarget | None | Unset, data)

        target = _parse_target(d.pop("Target", UNSET))

        def _parse_target_source(data: object) -> CaptainTargetSourceEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                target_source_type_0 = CaptainTargetSourceEnum(data)

                return target_source_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTargetSourceEnum | None | Unset, data)

        target_source = _parse_target_source(d.pop("TargetSource", UNSET))

        def _parse_fit_result(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fit_result = _parse_fit_result(d.pop("FitResult", UNSET))

        def _parse_size_band(data: object) -> None | SizeBandEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                size_band_type_0 = SizeBandEnum(data)

                return size_band_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | SizeBandEnum | Unset, data)

        size_band = _parse_size_band(d.pop("SizeBand", UNSET))

        def _parse_tiered_up_from_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tiered_up_from_model = _parse_tiered_up_from_model(d.pop("TieredUpFromModel", UNSET))

        def _parse_decision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        decision_id = _parse_decision_id(d.pop("DecisionId", UNSET))

        def _parse_decided_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                decided_utc_type_0 = datetime.datetime.fromisoformat(data)

                return decided_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        decided_utc = _parse_decided_utc(d.pop("DecidedUtc", UNSET))

        mission_assignment_explanation = cls(
            mission_id=mission_id,
            status=status,
            duty=duty,
            employee_reason=employee_reason,
            chooser=chooser,
            summary=summary,
            tier_up_count=tier_up_count,
            passed_over=passed_over,
            track_record=track_record,
            employee_id=employee_id,
            employee_name=employee_name,
            captain_id=captain_id,
            captain_name=captain_name,
            runtime=runtime,
            model=model,
            login_id=login_id,
            tier=tier,
            reason_code=reason_code,
            target=target,
            target_source=target_source,
            fit_result=fit_result,
            size_band=size_band,
            tiered_up_from_model=tiered_up_from_model,
            decision_id=decision_id,
            decided_utc=decided_utc,
        )

        mission_assignment_explanation.additional_properties = d
        return mission_assignment_explanation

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
