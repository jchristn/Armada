from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.contract_repair_kind_enum import ContractRepairKindEnum
from ..models.failure_cause_enum import FailureCauseEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..models.runtime_failure_kind_enum import RuntimeFailureKindEnum
from ..models.stage_disposition_enum import StageDispositionEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MissionAttempt")

_WIRE_NAMES = camel_names(
    "OutcomeId",
    "Attempt",
    "ReworkRound",
    "Disposition",
    "IsRepair",
    "TieredUp",
    "SuspectedCause",
    "IsEvaluation",
    "EndedUtc",
    "CaptainId",
    "CaptainName",
    "Runtime",
    "Model",
    "ModelProvider",
    "ModelEndpointId",
    "FailureKind",
    "FailureReason",
    "RuntimeFailureKind",
    "ContractRepairKind",
    "NextCaptainId",
    "JudgeVerdict",
    "StartedUtc",
    "DurationMs",
)


@_attrs_define
class MissionAttempt:
    """
    Attributes:
        outcome_id (str):
        attempt (int):
        rework_round (int):
        disposition (StageDispositionEnum):
        is_repair (bool):
        tiered_up (bool):
        suspected_cause (FailureCauseEnum):
        is_evaluation (bool):
        ended_utc (datetime.datetime):
        captain_id (None | str | Unset):
        captain_name (None | str | Unset):
        runtime (AgentRuntimeEnum | None | Unset):
        model (None | str | Unset):
        model_provider (None | str | Unset):
        model_endpoint_id (None | str | Unset):
        failure_kind (MissionFailureKindEnum | None | Unset):
        failure_reason (None | str | Unset):
        runtime_failure_kind (None | RuntimeFailureKindEnum | Unset):
        contract_repair_kind (ContractRepairKindEnum | None | Unset):
        next_captain_id (None | str | Unset):
        judge_verdict (None | str | Unset):
        started_utc (datetime.datetime | None | Unset):
        duration_ms (int | None | Unset):
    """

    outcome_id: str
    attempt: int
    rework_round: int
    disposition: StageDispositionEnum
    is_repair: bool
    tiered_up: bool
    suspected_cause: FailureCauseEnum
    is_evaluation: bool
    ended_utc: datetime.datetime
    captain_id: None | str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    runtime: AgentRuntimeEnum | None | Unset = UNSET
    model: None | str | Unset = UNSET
    model_provider: None | str | Unset = UNSET
    model_endpoint_id: None | str | Unset = UNSET
    failure_kind: MissionFailureKindEnum | None | Unset = UNSET
    failure_reason: None | str | Unset = UNSET
    runtime_failure_kind: None | RuntimeFailureKindEnum | Unset = UNSET
    contract_repair_kind: ContractRepairKindEnum | None | Unset = UNSET
    next_captain_id: None | str | Unset = UNSET
    judge_verdict: None | str | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    duration_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        outcome_id = self.outcome_id

        attempt = self.attempt

        rework_round = self.rework_round

        disposition = self.disposition.value

        is_repair = self.is_repair

        tiered_up = self.tiered_up

        suspected_cause = self.suspected_cause.value

        is_evaluation = self.is_evaluation

        ended_utc = utc_text(self.ended_utc)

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

        model_provider: None | str | Unset
        if isinstance(self.model_provider, Unset):
            model_provider = UNSET
        else:
            model_provider = self.model_provider

        model_endpoint_id: None | str | Unset
        if isinstance(self.model_endpoint_id, Unset):
            model_endpoint_id = UNSET
        else:
            model_endpoint_id = self.model_endpoint_id

        failure_kind: None | str | Unset
        if isinstance(self.failure_kind, Unset):
            failure_kind = UNSET
        elif isinstance(self.failure_kind, MissionFailureKindEnum):
            failure_kind = self.failure_kind.value
        else:
            failure_kind = self.failure_kind

        failure_reason: None | str | Unset
        if isinstance(self.failure_reason, Unset):
            failure_reason = UNSET
        else:
            failure_reason = self.failure_reason

        runtime_failure_kind: None | str | Unset
        if isinstance(self.runtime_failure_kind, Unset):
            runtime_failure_kind = UNSET
        elif isinstance(self.runtime_failure_kind, RuntimeFailureKindEnum):
            runtime_failure_kind = self.runtime_failure_kind.value
        else:
            runtime_failure_kind = self.runtime_failure_kind

        contract_repair_kind: None | str | Unset
        if isinstance(self.contract_repair_kind, Unset):
            contract_repair_kind = UNSET
        elif isinstance(self.contract_repair_kind, ContractRepairKindEnum):
            contract_repair_kind = self.contract_repair_kind.value
        else:
            contract_repair_kind = self.contract_repair_kind

        next_captain_id: None | str | Unset
        if isinstance(self.next_captain_id, Unset):
            next_captain_id = UNSET
        else:
            next_captain_id = self.next_captain_id

        judge_verdict: None | str | Unset
        if isinstance(self.judge_verdict, Unset):
            judge_verdict = UNSET
        else:
            judge_verdict = self.judge_verdict

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        duration_ms: int | None | Unset
        if isinstance(self.duration_ms, Unset):
            duration_ms = UNSET
        else:
            duration_ms = self.duration_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "OutcomeId": outcome_id,
                "Attempt": attempt,
                "ReworkRound": rework_round,
                "Disposition": disposition,
                "IsRepair": is_repair,
                "TieredUp": tiered_up,
                "SuspectedCause": suspected_cause,
                "IsEvaluation": is_evaluation,
                "EndedUtc": ended_utc,
            }
        )
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if model is not UNSET:
            field_dict["Model"] = model
        if model_provider is not UNSET:
            field_dict["ModelProvider"] = model_provider
        if model_endpoint_id is not UNSET:
            field_dict["ModelEndpointId"] = model_endpoint_id
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind
        if failure_reason is not UNSET:
            field_dict["FailureReason"] = failure_reason
        if runtime_failure_kind is not UNSET:
            field_dict["RuntimeFailureKind"] = runtime_failure_kind
        if contract_repair_kind is not UNSET:
            field_dict["ContractRepairKind"] = contract_repair_kind
        if next_captain_id is not UNSET:
            field_dict["NextCaptainId"] = next_captain_id
        if judge_verdict is not UNSET:
            field_dict["JudgeVerdict"] = judge_verdict
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if duration_ms is not UNSET:
            field_dict["DurationMs"] = duration_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        outcome_id = d.pop("OutcomeId")

        attempt = d.pop("Attempt")

        rework_round = d.pop("ReworkRound")

        disposition = StageDispositionEnum(d.pop("Disposition"))

        is_repair = d.pop("IsRepair")

        tiered_up = d.pop("TieredUp")

        suspected_cause = FailureCauseEnum(d.pop("SuspectedCause"))

        is_evaluation = d.pop("IsEvaluation")

        ended_utc = datetime.datetime.fromisoformat(d.pop("EndedUtc"))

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

        def _parse_model_provider(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_provider = _parse_model_provider(d.pop("ModelProvider", UNSET))

        def _parse_model_endpoint_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_endpoint_id = _parse_model_endpoint_id(d.pop("ModelEndpointId", UNSET))

        def _parse_failure_kind(data: object) -> MissionFailureKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                failure_kind_type_0 = MissionFailureKindEnum(data)

                return failure_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFailureKindEnum | None | Unset, data)

        failure_kind = _parse_failure_kind(d.pop("FailureKind", UNSET))

        def _parse_failure_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_reason = _parse_failure_reason(d.pop("FailureReason", UNSET))

        def _parse_runtime_failure_kind(data: object) -> None | RuntimeFailureKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                runtime_failure_kind_type_0 = RuntimeFailureKindEnum(data)

                return runtime_failure_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RuntimeFailureKindEnum | Unset, data)

        runtime_failure_kind = _parse_runtime_failure_kind(d.pop("RuntimeFailureKind", UNSET))

        def _parse_contract_repair_kind(data: object) -> ContractRepairKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                contract_repair_kind_type_0 = ContractRepairKindEnum(data)

                return contract_repair_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ContractRepairKindEnum | None | Unset, data)

        contract_repair_kind = _parse_contract_repair_kind(d.pop("ContractRepairKind", UNSET))

        def _parse_next_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        next_captain_id = _parse_next_captain_id(d.pop("NextCaptainId", UNSET))

        def _parse_judge_verdict(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        judge_verdict = _parse_judge_verdict(d.pop("JudgeVerdict", UNSET))

        def _parse_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        started_utc = _parse_started_utc(d.pop("StartedUtc", UNSET))

        def _parse_duration_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        duration_ms = _parse_duration_ms(d.pop("DurationMs", UNSET))

        mission_attempt = cls(
            outcome_id=outcome_id,
            attempt=attempt,
            rework_round=rework_round,
            disposition=disposition,
            is_repair=is_repair,
            tiered_up=tiered_up,
            suspected_cause=suspected_cause,
            is_evaluation=is_evaluation,
            ended_utc=ended_utc,
            captain_id=captain_id,
            captain_name=captain_name,
            runtime=runtime,
            model=model,
            model_provider=model_provider,
            model_endpoint_id=model_endpoint_id,
            failure_kind=failure_kind,
            failure_reason=failure_reason,
            runtime_failure_kind=runtime_failure_kind,
            contract_repair_kind=contract_repair_kind,
            next_captain_id=next_captain_id,
            judge_verdict=judge_verdict,
            started_utc=started_utc,
            duration_ms=duration_ms,
        )

        mission_attempt.additional_properties = d
        return mission_attempt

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
