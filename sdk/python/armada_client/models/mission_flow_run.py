from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..models.stage_disposition_enum import StageDispositionEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.mission_flow_usage import MissionFlowUsage


T = TypeVar("T", bound="MissionFlowRun")

_WIRE_NAMES = camel_names(
    "Attempt",
    "CaptainId",
    "CaptainName",
    "Runtime",
    "Model",
    "Disposition",
    "Verdict",
    "FailureReason",
    "FailureKind",
    "StartedUtc",
    "EndedUtc",
    "Usage",
)


@_attrs_define
class MissionFlowRun:
    """
    Attributes:
        attempt (int):
        captain_id (None | str | Unset):
        captain_name (None | str | Unset):
        runtime (AgentRuntimeEnum | None | Unset):
        model (None | str | Unset):
        disposition (None | StageDispositionEnum | Unset):
        verdict (None | str | Unset):
        failure_reason (None | str | Unset):
        failure_kind (MissionFailureKindEnum | None | Unset):
        started_utc (datetime.datetime | None | Unset):
        ended_utc (datetime.datetime | None | Unset):
        usage (MissionFlowUsage | None | Unset):
    """

    attempt: int
    captain_id: None | str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    runtime: AgentRuntimeEnum | None | Unset = UNSET
    model: None | str | Unset = UNSET
    disposition: None | StageDispositionEnum | Unset = UNSET
    verdict: None | str | Unset = UNSET
    failure_reason: None | str | Unset = UNSET
    failure_kind: MissionFailureKindEnum | None | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    ended_utc: datetime.datetime | None | Unset = UNSET
    usage: MissionFlowUsage | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.mission_flow_usage import MissionFlowUsage  # noqa: PLC0415

        attempt = self.attempt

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

        disposition: None | str | Unset
        if isinstance(self.disposition, Unset):
            disposition = UNSET
        elif isinstance(self.disposition, StageDispositionEnum):
            disposition = self.disposition.value
        else:
            disposition = self.disposition

        verdict: None | str | Unset
        if isinstance(self.verdict, Unset):
            verdict = UNSET
        else:
            verdict = self.verdict

        failure_reason: None | str | Unset
        if isinstance(self.failure_reason, Unset):
            failure_reason = UNSET
        else:
            failure_reason = self.failure_reason

        failure_kind: None | str | Unset
        if isinstance(self.failure_kind, Unset):
            failure_kind = UNSET
        elif isinstance(self.failure_kind, MissionFailureKindEnum):
            failure_kind = self.failure_kind.value
        else:
            failure_kind = self.failure_kind

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        ended_utc: None | str | Unset
        if isinstance(self.ended_utc, Unset):
            ended_utc = UNSET
        elif isinstance(self.ended_utc, datetime.datetime):
            ended_utc = utc_text(self.ended_utc)
        else:
            ended_utc = self.ended_utc

        usage: dict[str, Any] | None | Unset
        if isinstance(self.usage, Unset):
            usage = UNSET
        elif isinstance(self.usage, MissionFlowUsage):
            usage = self.usage.to_dict()
        else:
            usage = self.usage

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Attempt": attempt,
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
        if disposition is not UNSET:
            field_dict["Disposition"] = disposition
        if verdict is not UNSET:
            field_dict["Verdict"] = verdict
        if failure_reason is not UNSET:
            field_dict["FailureReason"] = failure_reason
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if ended_utc is not UNSET:
            field_dict["EndedUtc"] = ended_utc
        if usage is not UNSET:
            field_dict["Usage"] = usage

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mission_flow_usage import MissionFlowUsage  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        attempt = d.pop("Attempt")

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

        def _parse_disposition(data: object) -> None | StageDispositionEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                disposition_type_0 = StageDispositionEnum(data)

                return disposition_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageDispositionEnum | Unset, data)

        disposition = _parse_disposition(d.pop("Disposition", UNSET))

        def _parse_verdict(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verdict = _parse_verdict(d.pop("Verdict", UNSET))

        def _parse_failure_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_reason = _parse_failure_reason(d.pop("FailureReason", UNSET))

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

        def _parse_ended_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                ended_utc_type_0 = datetime.datetime.fromisoformat(data)

                return ended_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        ended_utc = _parse_ended_utc(d.pop("EndedUtc", UNSET))

        def _parse_usage(data: object) -> MissionFlowUsage | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                usage_type_0 = MissionFlowUsage.from_dict(data)

                return usage_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFlowUsage | None | Unset, data)

        usage = _parse_usage(d.pop("Usage", UNSET))

        mission_flow_run = cls(
            attempt=attempt,
            captain_id=captain_id,
            captain_name=captain_name,
            runtime=runtime,
            model=model,
            disposition=disposition,
            verdict=verdict,
            failure_reason=failure_reason,
            failure_kind=failure_kind,
            started_utc=started_utc,
            ended_utc=ended_utc,
            usage=usage,
        )

        mission_flow_run.additional_properties = d
        return mission_flow_run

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
