from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxAttempt")

_WIRE_NAMES = camel_names(
    "Attempt",
    "EntryId",
    "MissionId",
    "StageOutcomeId",
    "Kind",
    "ReasonExcerpt",
    "Runtime",
    "Model",
    "DurationMs",
    "CreatedUtc",
    "Source",
    "Disposition",
)


@_attrs_define
class BlackBoxAttempt:
    """
    Attributes:
        attempt (int):
        entry_id (None | str | Unset):
        mission_id (None | str | Unset):
        stage_outcome_id (None | str | Unset):
        kind (MissionFailureKindEnum | None | Unset):
        reason_excerpt (None | str | Unset):
        runtime (None | str | Unset):
        model (None | str | Unset):
        duration_ms (int | None | Unset):
        created_utc (datetime.datetime | None | Unset):
        source (None | str | Unset):
        disposition (None | str | Unset):
    """

    attempt: int
    entry_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    stage_outcome_id: None | str | Unset = UNSET
    kind: MissionFailureKindEnum | None | Unset = UNSET
    reason_excerpt: None | str | Unset = UNSET
    runtime: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    duration_ms: int | None | Unset = UNSET
    created_utc: datetime.datetime | None | Unset = UNSET
    source: None | str | Unset = UNSET
    disposition: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        attempt = self.attempt

        entry_id: None | str | Unset
        if isinstance(self.entry_id, Unset):
            entry_id = UNSET
        else:
            entry_id = self.entry_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        stage_outcome_id: None | str | Unset
        if isinstance(self.stage_outcome_id, Unset):
            stage_outcome_id = UNSET
        else:
            stage_outcome_id = self.stage_outcome_id

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, MissionFailureKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        reason_excerpt: None | str | Unset
        if isinstance(self.reason_excerpt, Unset):
            reason_excerpt = UNSET
        else:
            reason_excerpt = self.reason_excerpt

        runtime: None | str | Unset
        if isinstance(self.runtime, Unset):
            runtime = UNSET
        else:
            runtime = self.runtime

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        duration_ms: int | None | Unset
        if isinstance(self.duration_ms, Unset):
            duration_ms = UNSET
        else:
            duration_ms = self.duration_ms

        created_utc: None | str | Unset
        if isinstance(self.created_utc, Unset):
            created_utc = UNSET
        elif isinstance(self.created_utc, datetime.datetime):
            created_utc = utc_text(self.created_utc)
        else:
            created_utc = self.created_utc

        source: None | str | Unset
        if isinstance(self.source, Unset):
            source = UNSET
        else:
            source = self.source

        disposition: None | str | Unset
        if isinstance(self.disposition, Unset):
            disposition = UNSET
        else:
            disposition = self.disposition

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Attempt": attempt,
            }
        )
        if entry_id is not UNSET:
            field_dict["EntryId"] = entry_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if stage_outcome_id is not UNSET:
            field_dict["StageOutcomeId"] = stage_outcome_id
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if reason_excerpt is not UNSET:
            field_dict["ReasonExcerpt"] = reason_excerpt
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if model is not UNSET:
            field_dict["Model"] = model
        if duration_ms is not UNSET:
            field_dict["DurationMs"] = duration_ms
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if source is not UNSET:
            field_dict["Source"] = source
        if disposition is not UNSET:
            field_dict["Disposition"] = disposition

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        attempt = d.pop("Attempt")

        def _parse_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entry_id = _parse_entry_id(d.pop("EntryId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_stage_outcome_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        stage_outcome_id = _parse_stage_outcome_id(d.pop("StageOutcomeId", UNSET))

        def _parse_kind(data: object) -> MissionFailureKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = MissionFailureKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFailureKindEnum | None | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

        def _parse_reason_excerpt(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason_excerpt = _parse_reason_excerpt(d.pop("ReasonExcerpt", UNSET))

        def _parse_runtime(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runtime = _parse_runtime(d.pop("Runtime", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_duration_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        duration_ms = _parse_duration_ms(d.pop("DurationMs", UNSET))

        def _parse_created_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                created_utc_type_0 = datetime.datetime.fromisoformat(data)

                return created_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        created_utc = _parse_created_utc(d.pop("CreatedUtc", UNSET))

        def _parse_source(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source = _parse_source(d.pop("Source", UNSET))

        def _parse_disposition(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        disposition = _parse_disposition(d.pop("Disposition", UNSET))

        black_box_attempt = cls(
            attempt=attempt,
            entry_id=entry_id,
            mission_id=mission_id,
            stage_outcome_id=stage_outcome_id,
            kind=kind,
            reason_excerpt=reason_excerpt,
            runtime=runtime,
            model=model,
            duration_ms=duration_ms,
            created_utc=created_utc,
            source=source,
            disposition=disposition,
        )

        black_box_attempt.additional_properties = d
        return black_box_attempt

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
