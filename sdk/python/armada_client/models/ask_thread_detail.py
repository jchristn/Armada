from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.ask_thread import AskThread
    from ..models.ask_turn_progress import AskTurnProgress


T = TypeVar("T", bound="AskThreadDetail")

_WIRE_NAMES = camel_names(
    "Thread",
    "TrackedWorkCount",
    "PendingProposalCount",
    "PendingCliPermissionCount",
    "ActiveTurn",
)


@_attrs_define
class AskThreadDetail:
    """
    Attributes:
        thread (AskThread):
        tracked_work_count (int):
        pending_proposal_count (int):
        pending_cli_permission_count (int):
        active_turn (AskTurnProgress | None | Unset):
    """

    thread: AskThread
    tracked_work_count: int
    pending_proposal_count: int
    pending_cli_permission_count: int
    active_turn: AskTurnProgress | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.ask_turn_progress import AskTurnProgress  # noqa: PLC0415

        thread = self.thread.to_dict()

        tracked_work_count = self.tracked_work_count

        pending_proposal_count = self.pending_proposal_count

        pending_cli_permission_count = self.pending_cli_permission_count

        active_turn: dict[str, Any] | None | Unset
        if isinstance(self.active_turn, Unset):
            active_turn = UNSET
        elif isinstance(self.active_turn, AskTurnProgress):
            active_turn = self.active_turn.to_dict()
        else:
            active_turn = self.active_turn

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Thread": thread,
                "TrackedWorkCount": tracked_work_count,
                "PendingProposalCount": pending_proposal_count,
                "PendingCliPermissionCount": pending_cli_permission_count,
            }
        )
        if active_turn is not UNSET:
            field_dict["ActiveTurn"] = active_turn

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.ask_thread import AskThread  # noqa: PLC0415
        from ..models.ask_turn_progress import AskTurnProgress  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        thread = AskThread.from_dict(d.pop("Thread"))

        tracked_work_count = d.pop("TrackedWorkCount")

        pending_proposal_count = d.pop("PendingProposalCount")

        pending_cli_permission_count = d.pop("PendingCliPermissionCount")

        def _parse_active_turn(data: object) -> AskTurnProgress | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                active_turn_type_0 = AskTurnProgress.from_dict(data)

                return active_turn_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AskTurnProgress | None | Unset, data)

        active_turn = _parse_active_turn(d.pop("ActiveTurn", UNSET))

        ask_thread_detail = cls(
            thread=thread,
            tracked_work_count=tracked_work_count,
            pending_proposal_count=pending_proposal_count,
            pending_cli_permission_count=pending_cli_permission_count,
            active_turn=active_turn,
        )

        ask_thread_detail.additional_properties = d
        return ask_thread_detail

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
