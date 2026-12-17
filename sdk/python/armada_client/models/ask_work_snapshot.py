from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.ask_tracked_entity_type_enum import AskTrackedEntityTypeEnum
from ..models.ask_tracked_work_state_enum import AskTrackedWorkStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.ask_black_box_card import AskBlackBoxCard
    from ..models.ask_work_snapshot_counts import AskWorkSnapshotCounts


T = TypeVar("T", bound="AskWorkSnapshot")

_WIRE_NAMES = camel_names(
    "TrackedWorkId",
    "ThreadId",
    "EntityType",
    "EntityId",
    "Title",
    "State",
    "Found",
    "TotalCount",
    "CompletedCount",
    "FailedCount",
    "ActiveCount",
    "Progress",
    "MissionCount",
    "TargetCount",
    "Counts",
    "Status",
    "BlackBox",
    "ErrorText",
    "StartedUtc",
    "CompletedUtc",
    "CapturedUtc",
)


@_attrs_define
class AskWorkSnapshot:
    """
    Attributes:
        tracked_work_id (str):
        thread_id (str):
        entity_type (AskTrackedEntityTypeEnum):
        entity_id (str):
        title (str):
        state (AskTrackedWorkStateEnum):
        found (bool):
        total_count (int):
        completed_count (int):
        failed_count (int):
        active_count (int):
        progress (int):
        mission_count (int):
        target_count (int):
        counts (AskWorkSnapshotCounts):
        status (None | str | Unset):
        black_box (AskBlackBoxCard | None | Unset):
        error_text (None | str | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
        captured_utc (datetime.datetime | None | Unset):
    """

    tracked_work_id: str
    thread_id: str
    entity_type: AskTrackedEntityTypeEnum
    entity_id: str
    title: str
    state: AskTrackedWorkStateEnum
    found: bool
    total_count: int
    completed_count: int
    failed_count: int
    active_count: int
    progress: int
    mission_count: int
    target_count: int
    counts: AskWorkSnapshotCounts
    status: None | str | Unset = UNSET
    black_box: AskBlackBoxCard | None | Unset = UNSET
    error_text: None | str | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    captured_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.ask_black_box_card import AskBlackBoxCard  # noqa: PLC0415

        tracked_work_id = self.tracked_work_id

        thread_id = self.thread_id

        entity_type = self.entity_type.value

        entity_id = self.entity_id

        title = self.title

        state = self.state.value

        found = self.found

        total_count = self.total_count

        completed_count = self.completed_count

        failed_count = self.failed_count

        active_count = self.active_count

        progress = self.progress

        mission_count = self.mission_count

        target_count = self.target_count

        counts = self.counts.to_dict()

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        else:
            status = self.status

        black_box: dict[str, Any] | None | Unset
        if isinstance(self.black_box, Unset):
            black_box = UNSET
        elif isinstance(self.black_box, AskBlackBoxCard):
            black_box = self.black_box.to_dict()
        else:
            black_box = self.black_box

        error_text: None | str | Unset
        if isinstance(self.error_text, Unset):
            error_text = UNSET
        else:
            error_text = self.error_text

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        captured_utc: None | str | Unset
        if isinstance(self.captured_utc, Unset):
            captured_utc = UNSET
        elif isinstance(self.captured_utc, datetime.datetime):
            captured_utc = utc_text(self.captured_utc)
        else:
            captured_utc = self.captured_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TrackedWorkId": tracked_work_id,
                "ThreadId": thread_id,
                "EntityType": entity_type,
                "EntityId": entity_id,
                "Title": title,
                "State": state,
                "Found": found,
                "TotalCount": total_count,
                "CompletedCount": completed_count,
                "FailedCount": failed_count,
                "ActiveCount": active_count,
                "Progress": progress,
                "MissionCount": mission_count,
                "TargetCount": target_count,
                "Counts": counts,
            }
        )
        if status is not UNSET:
            field_dict["Status"] = status
        if black_box is not UNSET:
            field_dict["BlackBox"] = black_box
        if error_text is not UNSET:
            field_dict["ErrorText"] = error_text
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc
        if captured_utc is not UNSET:
            field_dict["CapturedUtc"] = captured_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.ask_black_box_card import AskBlackBoxCard  # noqa: PLC0415
        from ..models.ask_work_snapshot_counts import AskWorkSnapshotCounts  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tracked_work_id = d.pop("TrackedWorkId")

        thread_id = d.pop("ThreadId")

        entity_type = AskTrackedEntityTypeEnum(d.pop("EntityType"))

        entity_id = d.pop("EntityId")

        title = d.pop("Title")

        state = AskTrackedWorkStateEnum(d.pop("State"))

        found = d.pop("Found")

        total_count = d.pop("TotalCount")

        completed_count = d.pop("CompletedCount")

        failed_count = d.pop("FailedCount")

        active_count = d.pop("ActiveCount")

        progress = d.pop("Progress")

        mission_count = d.pop("MissionCount")

        target_count = d.pop("TargetCount")

        counts = AskWorkSnapshotCounts.from_dict(d.pop("Counts"))

        def _parse_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_black_box(data: object) -> AskBlackBoxCard | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                black_box_type_0 = AskBlackBoxCard.from_dict(data)

                return black_box_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AskBlackBoxCard | None | Unset, data)

        black_box = _parse_black_box(d.pop("BlackBox", UNSET))

        def _parse_error_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_text = _parse_error_text(d.pop("ErrorText", UNSET))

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

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        def _parse_captured_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                captured_utc_type_0 = datetime.datetime.fromisoformat(data)

                return captured_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        captured_utc = _parse_captured_utc(d.pop("CapturedUtc", UNSET))

        ask_work_snapshot = cls(
            tracked_work_id=tracked_work_id,
            thread_id=thread_id,
            entity_type=entity_type,
            entity_id=entity_id,
            title=title,
            state=state,
            found=found,
            total_count=total_count,
            completed_count=completed_count,
            failed_count=failed_count,
            active_count=active_count,
            progress=progress,
            mission_count=mission_count,
            target_count=target_count,
            counts=counts,
            status=status,
            black_box=black_box,
            error_text=error_text,
            started_utc=started_utc,
            completed_utc=completed_utc,
            captured_utc=captured_utc,
        )

        ask_work_snapshot.additional_properties = d
        return ask_work_snapshot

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
